/*
 * SPDX-FileCopyrightText: Copyright Corsinvest Srl
 * SPDX-License-Identifier: MIT
 */

using System.ComponentModel;
using System.Dynamic;
using System.Net.Http.Headers;
using Corsinvest.ProxmoxVE.Api.Extension.Utils;
using Corsinvest.ProxmoxVE.Api.Shared;
using Corsinvest.ProxmoxVE.Api.Shared.Models.Cluster;
using Corsinvest.ProxmoxVE.Api.Shared.Models.Common;
using Corsinvest.ProxmoxVE.Api.Shared.Models.Node;
using Corsinvest.ProxmoxVE.Api.Shared.Models.Vm;
using Corsinvest.ProxmoxVE.Api.Shared.Utils;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace Corsinvest.ProxmoxVE.Api.Extension;

/// <summary>
/// Client extension
/// </summary>
public static class ClientExtension
{
    #region Cluster
    /// <summary>
    /// Get resources
    /// </summary>
    public static Task<IEnumerable<ClusterResource>> GetResourcesAsync(this PveClient client, ClusterResourceType resourceType)
        => client.Cluster.Resources.GetAsync(resourceType);

    /// <summary>
    /// Get resource type
    /// </summary>
    public static Task<IEnumerable<ClusterResource>> GetResourcesAsync(this PveClient client, string type)
        => client.Cluster.Resources.GetAsync(type);

    /// <summary>
    /// Get host and ip
    /// </summary>
    /// <returns>Dictionary host, ip</returns>
    public static async Task<IReadOnlyDictionary<string, string>> GetHostAndIpAsync(this PveClient client)
        => (await client.Cluster.Status.GetAsync())
                .Where(a => a.Type == PveConstants.KeyApiNode)
                .ToDictionary(a => a.Name, a => a.IpAddress);

    /// <summary>
    /// Retrieves the next free VM/CT ID from the cluster, or validates a preferred VMID.
    /// </summary>
    /// <remarks>
    /// The ID returned by <c>/cluster/nextid</c> is not reserved: two parallel calls may receive the same ID.
    /// </remarks>
    /// <param name="client">The Proxmox VE client.</param>
    /// <param name="vmId">Optional preferred VMID to check for availability.</param>
    /// <returns>The next available VMID.</returns>
    /// <exception cref="PveResultException">Thrown when the API call fails.</exception>
    public static async Task<int> GetNextVmIdAsync(this PveClient client, int? vmId = null)
    {
        ArgumentNullException.ThrowIfNull(client);

        if (vmId.HasValue && vmId.Value <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(vmId), "VM ID must be greater than zero.");
        }

        var result = await client.Cluster.Nextid.Nextid(vmId);
        if (!result.IsSuccessStatusCode)
        {
            throw new PveResultException(result, $"Failed to retrieve next free VMID: {result.ReasonPhrase}");
        }

        return result.ToData<int>();
    }
    #endregion

    #region HA
    private static string FormatHaSid(long vmId, VmType vmType) => $"{(vmType == VmType.Lxc ? "ct" : "vm")}:{vmId}";

    /// <summary>
    /// Get a specific HA resource by its SID (e.g. vm:100 or ct:101).
    /// Returns null if the resource is not found; throws PveResultException on API errors.
    /// </summary>
    public static async Task<ClusterHaResource> GetHaResourceAsync(this PveClient client, string sid)
    {
        if (string.IsNullOrWhiteSpace(sid))
        {
            return null;
        }

        var resources = await client.Cluster.Ha.Resources.GetAsync();
        return resources?.FirstOrDefault(r => string.Equals(r.Sid, sid, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Get a specific HA resource by VMID and type.
    /// Returns null if the resource is not found; throws PveResultException on API errors.
    /// </summary>
    public static Task<ClusterHaResource> GetHaResourceAsync(this PveClient client, long vmId, VmType vmType = VmType.Qemu)
        => client.GetHaResourceAsync(FormatHaSid(vmId, vmType));

    /// <summary>
    /// Create an HA resource for a guest.
    /// When <paramref name="state"/> is null (default), Proxmox VE applies its server-side default ('started').
    /// </summary>
    public static Task<Result> CreateHaResourceAsync(
        this PveClient client,
        long vmId,
        VmType vmType = VmType.Qemu,
        string state = null,
        string comment = null,
        int? maxRestart = null,
        int? maxRelocate = null,
        bool? autoRebalance = null,
        bool? failback = null)
        => client.Cluster.Ha.Resources.Create(
            sid: FormatHaSid(vmId, vmType),
            state: state,
            comment: comment,
            max_restart: maxRestart,
            max_relocate: maxRelocate,
            auto_rebalance: autoRebalance,
            failback: failback
        );

    /// <summary>
    /// Ensure an HA resource exists: creates it if absent, or updates its configuration if it already exists.
    /// When <paramref name="state"/> is null (default), an existing resource retains its current state on update,
    /// while an absent resource is created with Proxmox VE's server-side default state ('started').
    /// </summary>
    public static async Task<Result> EnsureHaResourceAsync(
        this PveClient client,
        long vmId,
        VmType vmType = VmType.Qemu,
        string state = null,
        string comment = null,
        int? maxRestart = null,
        int? maxRelocate = null,
        bool? autoRebalance = null,
        bool? failback = null)
    {
        string sid = FormatHaSid(vmId, vmType);
        var existing = await client.GetHaResourceAsync(sid);
        if (existing == null)
        {
            return await client.CreateHaResourceAsync(
                vmId: vmId,
                vmType: vmType,
                state: state,
                comment: comment,
                maxRestart: maxRestart,
                maxRelocate: maxRelocate,
                autoRebalance: autoRebalance,
                failback: failback
            );
        }

        return await client.UpdateHaResourceAsync(
            vmId: vmId,
            vmType: vmType,
            state: state,
            comment: comment,
            maxRestart: maxRestart,
            maxRelocate: maxRelocate,
            autoRebalance: autoRebalance,
            failback: failback
        );
    }

    /// <summary>
    /// Update configuration of an HA resource.
    /// </summary>
    public static Task<Result> UpdateHaResourceAsync(
        this PveClient client,
        long vmId,
        VmType vmType = VmType.Qemu,
        string state = null,
        string comment = null,
        int? maxRestart = null,
        int? maxRelocate = null,
        bool? autoRebalance = null,
        bool? failback = null)
        => client.Cluster.Ha.Resources[FormatHaSid(vmId, vmType)].Update(
            state: state,
            comment: comment,
            max_restart: maxRestart,
            max_relocate: maxRelocate,
            auto_rebalance: autoRebalance,
            failback: failback
        );

    /// <summary>
    /// Delete an HA resource by sid (e.g. vm:100 or ct:100).
    /// </summary>
    public static async Task<bool> DeleteHaResourceAsync(
        this PveClient client,
        string sid,
        bool? purge = null,
        bool ignoreNotFound = true)
    {
        if (string.IsNullOrWhiteSpace(sid))
        {
            return ignoreNotFound;
        }

        if (ignoreNotFound)
        {
            var existing = await client.GetHaResourceAsync(sid);
            if (existing == null)
            {
                return true;
            }
        }

        var result = await client.Cluster.Ha.Resources[sid].Delete(purge: purge);
        return result.IsSuccessStatusCode;
    }

    /// <summary>
    /// Delete an HA resource by VM ID and type.
    /// </summary>
    public static Task<bool> DeleteHaResourceAsync(
        this PveClient client,
        long vmId,
        VmType vmType = VmType.Qemu,
        bool? purge = null,
        bool ignoreNotFound = true)
        => client.DeleteHaResourceAsync(FormatHaSid(vmId, vmType), purge, ignoreNotFound);
    #endregion

    #region Nodes
    /// <summary>
    /// Return all nodes info.
    /// </summary>
    public static async Task<IEnumerable<IClusterResourceNode>> GetNodesAsync(this PveClient client)
        => await client.GetResourcesAsync(ClusterResourceType.Node);

    /// <summary>
    /// Get node info from id.
    /// </summary>
    public static async Task<IClusterResourceNode> GetNodeAsync(this PveClient client, string node)
        => (await GetNodesAsync(client)).FirstOrDefault(a => a.Node == node) ??
                    throw new ArgumentException($"Node '{node}' not found!");

    /// <summary>
    /// Returns the x86-64 CPU compatibility level for each online node in the cluster.
    /// The minimum level across all nodes is the safest CPU type to assign to VMs
    /// for live migration compatibility.
    /// </summary>
    /// <returns>List of (Node name, CpuX86Level) tuples</returns>
    public static async Task<IEnumerable<(string Node, CpuX86Level Level)>> GetClusterCpuX86LevelsAsync(this PveClient client)
    {
        var resources = await client.Cluster.Resources.GetAsync();
        var onlineNodes = resources.Where(a => a.ResourceType == ClusterResourceType.Node && a.IsOnline);

        var result = new List<(string, CpuX86Level)>();
        foreach (var node in onlineNodes)
        {
            var status = await client.Nodes[node.Node].Status.GetAsync();
            var flags = status?.CpuInfo?.Flags ?? string.Empty;
            result.Add((node.Node, NodeHelper.GetCpuX86Level(flags)));
        }
        return result;
    }
    #endregion

    #region Storage
    /// <summary>
    /// Return all storage info.
    /// </summary>
    public static async Task<IEnumerable<IClusterResourceStorage>> GetStoragesAsync(this PveClient client)
        => await client.GetResourcesAsync(ClusterResourceType.Storage);

    /// <summary>
    /// Get storage info from id.
    /// </summary>
    public static async Task<IClusterResourceStorage> GetStorageAsync(this PveClient client, string storage)
        => (await GetStoragesAsync(client)).FirstOrDefault(a => a.Storage == storage) ??
                    throw new ArgumentException($"Storage '{storage}' not found!");
    #endregion

    #region Vm
    /// <summary>
    /// Get all VM/CT from cluster.
    /// </summary>
    public static async Task<IEnumerable<IClusterResourceVm>> GetVmsAsync(this PveClient client)
        => (await client.GetResourcesAsync(ClusterResourceType.Vm))
                        .OrderBy(a => a.Node)
                        .ThenBy(a => a.VmId);

    /// <summary>
    /// Get VM/CT from id or name.
    /// </summary>
    public static Task<IClusterResourceVm> GetVmAsync(this PveClient client, long vmId)
        => client.GetVmAsync(vmId + string.Empty);

    /// <summary>
    /// Get VM/CT from id or name.
    /// </summary>
    public static async Task<IClusterResourceVm> GetVmAsync(this PveClient client, string vmIdOrName)
        => (await GetVmsAsync(client)).FirstOrDefault(a => VmHelper.CheckIdOrName(a, vmIdOrName)) ??
                throw new ArgumentException($"VM/CT '{vmIdOrName}' not found!");

    /// <summary>
    /// Get vms from jolly.
    /// </summary>
    /// <param name="client"></param>
    /// <param name="jolly">all for all vm,
    /// <para>@all-nodeName all vm in host,</para>
    /// <para>@node-nodeName all vm in host,</para>
    /// <para>@pool-name all vm in pool,</para>
    /// <para>@tag-name all vm contain tags,</para>
    /// <para>vmid id vm</para>
    /// <para>Range 100:104 return vm with id in range</para>
    /// <para>start with '-' exclude vm</para>
    /// <para>comma separated</para>
    /// </param>
    public static async Task<IEnumerable<IClusterResourceVm>> GetVmsAsync(this PveClient client, string jolly)
    {
        IEnumerable<Shared.Models.Pool.PoolItem> pools = null;

        async Task<IEnumerable<string>> GetPoolMemberIdsAsync(string name)
        {
            pools ??= await client.Pools.GetAsync();

            //nested pool ids are separated by '/', a child starts with the parent id followed by '/'
            var poolNames = pools.Select(a => a.Id)
                                 .Where(a => string.Equals(a, name, StringComparison.OrdinalIgnoreCase)
                                                || a.StartsWith(name + "/", StringComparison.OrdinalIgnoreCase))
                                 .ToList();

            var memberIds = new HashSet<string>();
            foreach (var poolName in poolNames)
            {
                //use 'GET /pools?poolid=' because 'GET /pools/{poolid}' does not support nested pools
                var pool = (await client.Pools.GetAsync(poolName)).FirstOrDefault();
                if (pool == null) { continue; }
                memberIds.UnionWith(pool.Members.Select(a => a.Id));
            }

            return memberIds;
        }

        return await VmHelper.GetVmsFromJollyAsync(await GetVmsAsync(client), jolly, GetPoolMemberIdsAsync);
    }

    /// <summary>
    /// Change status VM/CT
    /// </summary>
    public static Task<Result> ChangeStatusVmAsync(this PveClient client, long vmId, string status)
        => client.ChangeStatusVmAsync(vmId, Enum.Parse<VmStatus>(status, true));

    /// <summary>
    /// Change status VM/CT
    /// </summary>
    public static async Task<Result> ChangeStatusVmAsync(this PveClient client, long vmId, VmStatus status)
    {
        var vm = await client.GetVmAsync(vmId);
        return await VmHelper.ChangeStatusVmAsync(client, vm.Node, vm.VmType, vm.VmId, status);
    }

    /// <summary>
    /// Get Vm Status
    /// </summary>
    public static async Task<VmBaseStatusCurrent> GetVmStatusAsync(this PveClient client,
                                                                   string node,
                                                                   VmType vmType,
                                                                   long vmId)
        => vmType switch
        {
            VmType.Qemu => await client.Nodes[node].Qemu[vmId].Status.Current.GetAsync(),
            VmType.Lxc => await client.Nodes[node].Lxc[vmId].Status.Current.GetAsync(),
            _ => throw new InvalidEnumArgumentException(),
        };

    /// <summary>
    /// Get Vm Config
    /// </summary>
    public static async Task<VmConfig> GetVmConfigAsync(this PveClient client,
                                                        string node,
                                                        VmType vmType,
                                                        long vmId)
        => vmType switch
        {
            VmType.Qemu => await client.Nodes[node].Qemu[vmId].Config.GetAsync(),
            VmType.Lxc => await client.Nodes[node].Lxc[vmId].Config.GetAsync(),
            _ => throw new InvalidEnumArgumentException(),
        };

    /// <summary>
    /// Unlock vm
    /// </summary>
    public static async Task<Result> VmUnlockAsync(this PveClient client, string node, VmType vmType, long vmId)
        => vmType switch
        {
            VmType.Qemu => await client.Nodes[node].Qemu[vmId].Config.UpdateVm(delete: "lock", skiplock: true),
            VmType.Lxc => await client.Nodes[node].Lxc[vmId].Config.UpdateVm(delete: "lock"),
            _ => throw new InvalidEnumArgumentException(),
        };

    /// <summary>
    /// Get Vm RrdData
    /// </summary>
    public static async Task<IEnumerable<VmRrdData>> GetVmRrdDataAsync(this PveClient client,
                                                                       string node,
                                                                       VmType vmType,
                                                                       long vmId,
                                                                       RrdDataTimeFrame rrdDataTimeFrame,
                                                                       RrdDataConsolidation rrdDataConsolidation)
        => vmType switch
        {
            VmType.Qemu => await client.Nodes[node].Qemu[vmId].Rrddata.GetAsync(rrdDataTimeFrame, rrdDataConsolidation),
            VmType.Lxc => await client.Nodes[node].Lxc[vmId].Rrddata.GetAsync(rrdDataTimeFrame, rrdDataConsolidation),
            _ => throw new InvalidEnumArgumentException(),
        };
    #endregion

    /// <summary>
    /// Get Vm Ids
    /// </summary>
    public static async Task<IEnumerable<string>> GetVmIdsAsync(this PveClient client,
                                                                bool addAll,
                                                                bool addNodes,
                                                                bool addPools,
                                                                bool addTags,
                                                                bool addVmId,
                                                                bool addVmName)
    {
        var vmIds = new List<string>();
        var resources = await client.GetResourcesAsync(ClusterResourceType.All);

        if (addAll) { vmIds.Add("@all"); }

        if (addNodes)
        {
            //old
            vmIds.AddRange(resources.Where(a => a.ResourceType == ClusterResourceType.Node && a.IsOnline)
                                    .OrderBy(a => a.Node)
                                    .Select(a => $"@all-{a.Node}"));

            vmIds.AddRange(resources.Where(a => a.ResourceType == ClusterResourceType.Node && a.IsOnline)
                                    .OrderBy(a => a.Node)
                                    .Select(a => $"@node-{a.Node}"));
        }

        if (addPools)
        {
            vmIds.AddRange(resources.Where(a => a.ResourceType == ClusterResourceType.Pool)
                                    .OrderBy(a => a.Pool)
                                    .Select(a => $"@pool-{a.Pool}"));
        }

        if (addTags)
        {
            var tags = (await client.Cluster.Options.GetAsync()).AllowedTags ?? [];
            vmIds.AddRange(tags.Select(a => $"@tag-{a}"));
        }

        var vms = resources.Where(a => a.ResourceType == ClusterResourceType.Vm && !a.IsUnknown);
        if (addVmId) { vmIds.AddRange(vms.Select(a => a.VmId + string.Empty).Order()); }
        if (addVmName) { vmIds.AddRange(vms.Select(a => a.Name).Order()); }

        return vmIds.Distinct();
    }

    /// <summary>
    /// Upload templates, ISO images and disks to import.
    /// </summary>
    /// <param name="client"></param>
    /// <param name="node">Node.</param>
    /// <param name="storage">Node.</param>
    /// <param name="content">Content type.
    ///   Enum: iso,vztmpl,import</param>
    /// <param name="fileStream">Stream of file</param>
    /// <param name="fileName">The name of the file to create. Caution: This will be normalized!</param>
    /// <param name="cancellationToken"></param>
    /// <param name="secondsTimeout">Timeout in secods</param>
    /// <param name="checksum">The expected checksum of the file.</param>
    /// <param name="checksumAlgorithm">The algorithm to calculate the checksum of the file.
    ///   Enum: md5,sha1,sha224,sha256,sha384,sha512</param>
    /// <param name="tmpFileName">The source file name. This parameter is usually set by the REST handler.
    /// You can only overwrite it when connecting to the trusted port on localhost.
    /// Not sent: the form of an upload has no such field.</param>
    public static async Task<Result> UploadFileToStorageAsync(this PveClient client,
                                                          string node,
                                                          string storage,
                                                          string content,
                                                          Stream fileStream,
                                                          string fileName,
                                                          CancellationToken cancellationToken,
                                                          int secondsTimeout = 600,
                                                          string checksum = null,
                                                          string checksumAlgorithm = null,
                                                          string tmpFileName = null)
    {
        if (!new[] { "iso", "vztmpl", "import" }.Contains(content)) { throw new PveException("Content type non valid! 'iso', 'vztmpl' or 'import'"); }

        var boundary = Guid.NewGuid().ToString();
        var mpfdContent = new MultipartFormDataContent(boundary) { { new StringContent(content), "\"content\"" } };

        //Proxmox VE reads the fields before the file and in this order
        if (checksumAlgorithm != null) { mpfdContent.Add(new StringContent(checksumAlgorithm), "\"checksum-algorithm\""); }
        if (checksum != null) { mpfdContent.Add(new StringContent(checksum), "\"checksum\""); }

        mpfdContent.Add(new StreamContent(fileStream), "\"filename\"", $"\"{fileName}\"");

        var parameters = new Dictionary<string, object>
        {
             { "content", content },
             { "checksum", checksum },
             { "checksum-algorithm", checksumAlgorithm },
             { "tmpfilename", tmpFileName }
        };

        mpfdContent.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");

        //the timeout of the HttpClient cannot change after the first request: the time of the upload is counted here
        using var cts = client.CreateTimeoutTokenSource(TimeSpan.FromSeconds(secondsTimeout), cancellationToken);

        var resource = $"/nodes/{node}/storage/{storage}/upload";
        var request = client.CreateHttpRequestMessage(HttpMethod.Post, client.GetApiUrl() + resource);
        request.Content = mpfdContent;

        var response = await client.GetHttpClient().SendAsync(request, cts.Token);
        var result = new Result(JsonConvert.DeserializeObject<ExpandoObject>(await response.Content.ReadAsStringAsync()),
                                response.StatusCode,
                                response.ReasonPhrase,
                                response.IsSuccessStatusCode,
                                resource,
                                parameters,
                                MethodType.Create,
                                ResponseType.Json,
                                TimeSpan.Zero);

        return result;
    }

    /// <summary>
    /// Get default web console type
    /// </summary>
    public static async Task<WebConsoleType> GetDefaultWebConsoleAsync(this PveClient client)
        => (await client.Cluster.Options.GetAsync()).Console switch
        {
            "vv" => WebConsoleType.Spice,
            "html5" => WebConsoleType.NoVnc,
            "xtermjs" => WebConsoleType.XtermJs,
            _ => WebConsoleType.XtermJs
        };

    /// <summary>
    /// Get disk smart info
    /// </summary>
    public static async Task<NodeDiskSmart> GetDiskSmart(this PveClient client, string node, string devPath)
    {
        try
        {
            return await client.Nodes[node].Disks.Smart.GetAsync(devPath);
        }
        catch (Exception ex)
        {
            return new()
            {
                Attributes = [new() { Id = "0", Name = "Error", Raw = ex.Message, Value = -1 }]
            };
        }
    }

    /// <summary>
    /// Get cluster info
    /// </summary>
    public static async Task<(ClusterType Type, string Name)> GetClusterInfoAsync(this PveClient client)
    {
        var status = await client.Cluster.Status.GetAsync();
        var clusterName = status.FirstOrDefault(a => a.Type == PveConstants.KeyApiCluster)?.Name;

        var type = string.IsNullOrEmpty(clusterName)
                        ? ClusterType.SingleNode
                        : ClusterType.Cluster;

        var name = string.IsNullOrEmpty(clusterName)
                        ? status.FirstOrDefault()!.Name
                        : clusterName;

        return (type, name);
    }

    /// <summary>
    /// Waits for the task started by a call and checks its exit status.
    /// Returns the task log lines when the task ended with warnings, so callers do not read the log again.
    /// With requireTask, a successful call that returned no task to wait for throws <see cref="PveResultException"/>.
    /// </summary>
    internal static async Task<(string Upid, string ExitStatus, IReadOnlyList<string> Log)> WaitAndCheckTaskAsync(
        this PveClient client,
        Result result,
        string node,
        VmType vmType,
        long vmId,
        string operation,
        int wait,
        long timeout,
        bool requireTask = false)
    {
        if (requireTask
            && result.IsSuccessStatusCode
            && timeout > 0
            && PveClientBase.GetTaskFromResult(result) is null)
        {
            throw new PveResultException(result, $"{operation} of {vmType} {vmId} returned no task to wait for");
        }

        if (!await client.WaitForTaskToFinishAsync(result, wait, timeout))
        {
            throw new TimeoutException($"Timed out waiting {timeout}ms for {operation.ToLowerInvariant()} task of {vmType} {vmId} on node '{node}' to finish.");
        }

        if (timeout <= 0 || PveClientBase.GetTaskFromResult(result) is not { } upid)
        {
            return (null, null, []);
        }

        var exitStatus = await client.GetExitStatusTaskAsync(upid);
        var isWarning = exitStatus?.StartsWith("WARNINGS", StringComparison.OrdinalIgnoreCase) ?? false;
        if (!string.Equals(exitStatus, "OK", StringComparison.OrdinalIgnoreCase) && !isWarning)
        {
            throw new PveResultException(result, $"{operation} task for {vmType} {vmId} failed with exit status: {exitStatus}");
        }

        IReadOnlyList<string> log = [];
        if (isWarning)
        {
            try
            {
                log = [.. await client.Nodes[node].Tasks[upid].Log.GetAsync()];
                var logger = client.LoggerFactory.CreateLogger(typeof(ClientExtension));
                foreach (var line in log)
                {
                    if (line.Contains("warning", StringComparison.OrdinalIgnoreCase))
                    {
                        logger.LogWarning("{Operation} {VmType} {VmId} completed with warning: {Line}", operation, vmType, vmId, line);
                    }
                }
            }
            catch
            {
                // Ignore task log read failures
            }
        }

        return (upid, exitStatus, log);
    }
}
