/*
 * SPDX-FileCopyrightText: Copyright Corsinvest Srl
 * SPDX-License-Identifier: MIT
 */

using System.ComponentModel;
using Corsinvest.ProxmoxVE.Api.Shared.Models.Vm;

namespace Corsinvest.ProxmoxVE.Api.Extension.Utils;

/// <summary>
/// Unified VM and LXC container cloning and template conversion helpers.
/// </summary>
public static class CloneHelper
{
    /// <summary>
    /// Clones a QEMU VM or LXC container, automatically allocating a free VMID if omitted
    /// and awaiting the background task completion.
    /// </summary>
    /// <remarks>
    /// When <paramref name="newVmId"/> is null, the ID returned by <c>/cluster/nextid</c> is not reserved:
    /// two parallel clones may receive the same ID.
    /// </remarks>
    /// <param name="client">The Proxmox VE client.</param>
    /// <param name="node">Source node name.</param>
    /// <param name="vmType">Guest type (Qemu or Lxc).</param>
    /// <param name="vmId">Source VM or container ID.</param>
    /// <param name="newVmId">Target VMID. If null, the next free cluster VMID is automatically allocated.</param>
    /// <param name="name">Name (QEMU) or hostname (LXC) for the cloned guest.</param>
    /// <param name="description">Optional description for the cloned guest.</param>
    /// <param name="pool">Optional resource pool to add the cloned guest to.</param>
    /// <param name="targetNode">Optional target node for the clone (must be on shared storage if different from source).</param>
    /// <param name="targetStorage">Optional target storage for full clones.</param>
    /// <param name="fullClone">If true, creates a full copy of all disks; if false, creates a linked clone (requires source to be a template); null uses Proxmox VE default.</param>
    /// <param name="snapName">Optional snapshot name to clone from.</param>
    /// <param name="format">Target disk format (QEMU only, e.g. "raw", "qcow2", "vmdk").</param>
    /// <param name="bwlimit">Optional I/O bandwidth limit in KiB/s.</param>
    /// <param name="timeout">Timeout in milliseconds to wait for the clone task. Default 300,000 (5 minutes). 0 to not wait.</param>
    /// <param name="wait">Polling interval in milliseconds when awaiting the task. Default 500.</param>
    /// <returns>A tuple containing the resolved target VMID and the API Result.</returns>
    /// <exception cref="InvalidOperationException">Thrown when <paramref name="fullClone"/> is false and the source guest is not a template.</exception>
    /// <exception cref="TimeoutException">Thrown when the clone task does not finish within <paramref name="timeout"/>.</exception>
    /// <exception cref="PveResultException">Thrown when the clone task finishes with an error exit status.</exception>
    public static async Task<(int NewVmId, Result Result)> CloneAsync(
        PveClient client,
        string node,
        VmType vmType,
        long vmId,
        int? newVmId = null,
        string name = null,
        string description = null,
        string pool = null,
        string targetNode = null,
        string targetStorage = null,
        bool? fullClone = null,
        string snapName = null,
        string format = null,
        int? bwlimit = null,
        long timeout = 300000,
        int wait = 500)
    {
        ArgumentNullException.ThrowIfNull(client);
        if (string.IsNullOrWhiteSpace(node)) { throw new ArgumentException("Node cannot be null or empty.", nameof(node)); }
        if (vmId <= 0) { throw new ArgumentOutOfRangeException(nameof(vmId), "VM ID must be greater than zero."); }

        if (vmType == VmType.Lxc && !string.IsNullOrWhiteSpace(format))
        {
            throw new ArgumentException("Target disk format is only supported for QEMU VMs.", nameof(format));
        }

        if (newVmId.HasValue && newVmId.Value <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(newVmId), "Target VM ID must be greater than zero.");
        }

        node = node.Trim();

        if (fullClone == false)
        {
            var config = await client.GetVmConfigAsync(node, vmType, vmId);
            if (config is { Template: false })
            {
                throw new InvalidOperationException($"Cannot create a linked clone of {vmType} {vmId} because it is not a template.");
            }
        }

        var resolvedVmId = newVmId ?? await client.GetNextVmIdAsync();

        var result = vmType switch
        {
            VmType.Qemu => await client.Nodes[node].Qemu[vmId].Clone.CloneVm(
                newid: resolvedVmId,
                bwlimit: bwlimit,
                description: description,
                format: format,
                full: fullClone,
                name: name,
                pool: pool,
                snapname: snapName,
                storage: targetStorage,
                target: targetNode),
            VmType.Lxc => await client.Nodes[node].Lxc[vmId].Clone.CloneVm(
                newid: resolvedVmId,
                bwlimit: bwlimit,
                description: description,
                full: fullClone,
                hostname: name,
                pool: pool,
                snapname: snapName,
                storage: targetStorage,
                target: targetNode),
            _ => throw new InvalidEnumArgumentException(nameof(vmType), (int)vmType, typeof(VmType)),
        };

        await client.WaitAndCheckTaskAsync(result, node, vmType, vmId, "Clone", wait, timeout);

        return (resolvedVmId, result);
    }

    /// <summary>
    /// Clones a QEMU VM or LXC container by resolving its node and type automatically from its VMID.
    /// </summary>
    /// <param name="client">The Proxmox VE client.</param>
    /// <param name="vmId">Source VM or container ID.</param>
    /// <param name="newVmId">Target VMID. If null, the next free cluster VMID is automatically allocated.</param>
    /// <param name="name">Name (QEMU) or hostname (LXC) for the cloned guest.</param>
    /// <param name="description">Optional description for the cloned guest.</param>
    /// <param name="pool">Optional resource pool to add the cloned guest to.</param>
    /// <param name="targetNode">Optional target node for the clone (must be on shared storage if different from source).</param>
    /// <param name="targetStorage">Optional target storage for full clones.</param>
    /// <param name="fullClone">If true, creates a full copy of all disks; if false, creates a linked clone (requires source to be a template); null uses Proxmox VE default.</param>
    /// <param name="snapName">Optional snapshot name to clone from.</param>
    /// <param name="format">Target disk format (QEMU only, e.g. "raw", "qcow2", "vmdk").</param>
    /// <param name="bwlimit">Optional I/O bandwidth limit in KiB/s.</param>
    /// <param name="timeout">Timeout in milliseconds to wait for the clone task. Default 300,000 (5 minutes). 0 to not wait.</param>
    /// <param name="wait">Polling interval in milliseconds when awaiting the task. Default 500.</param>
    /// <returns>A tuple containing the resolved target VMID and the API Result.</returns>
    public static async Task<(int NewVmId, Result Result)> CloneAsync(
        PveClient client,
        long vmId,
        int? newVmId = null,
        string name = null,
        string description = null,
        string pool = null,
        string targetNode = null,
        string targetStorage = null,
        bool? fullClone = null,
        string snapName = null,
        string format = null,
        int? bwlimit = null,
        long timeout = 300000,
        int wait = 500)
    {
        ArgumentNullException.ThrowIfNull(client);
        var vm = await client.GetVmAsync(vmId);
        return await CloneAsync(client, vm.Node, vm.VmType, vm.VmId, newVmId, name, description, pool,
                                targetNode, targetStorage, fullClone, snapName, format, bwlimit, timeout, wait);
    }

    /// <summary>
    /// Clones a QEMU VM or LXC container by resolving its node and type automatically from its VMID or name.
    /// </summary>
    /// <param name="client">The Proxmox VE client.</param>
    /// <param name="vmIdOrName">Source VM or container ID or name.</param>
    /// <param name="newVmId">Target VMID. If null, the next free cluster VMID is automatically allocated.</param>
    /// <param name="name">Name (QEMU) or hostname (LXC) for the cloned guest.</param>
    /// <param name="description">Optional description for the cloned guest.</param>
    /// <param name="pool">Optional resource pool to add the cloned guest to.</param>
    /// <param name="targetNode">Optional target node for the clone (must be on shared storage if different from source).</param>
    /// <param name="targetStorage">Optional target storage for full clones.</param>
    /// <param name="fullClone">If true, creates a full copy of all disks; if false, creates a linked clone (requires source to be a template); null uses Proxmox VE default.</param>
    /// <param name="snapName">Optional snapshot name to clone from.</param>
    /// <param name="format">Target disk format (QEMU only, e.g. "raw", "qcow2", "vmdk").</param>
    /// <param name="bwlimit">Optional I/O bandwidth limit in KiB/s.</param>
    /// <param name="timeout">Timeout in milliseconds to wait for the clone task. Default 300,000 (5 minutes). 0 to not wait.</param>
    /// <param name="wait">Polling interval in milliseconds when awaiting the task. Default 500.</param>
    /// <returns>A tuple containing the resolved target VMID and the API Result.</returns>
    public static async Task<(int NewVmId, Result Result)> CloneAsync(
        PveClient client,
        string vmIdOrName,
        int? newVmId = null,
        string name = null,
        string description = null,
        string pool = null,
        string targetNode = null,
        string targetStorage = null,
        bool? fullClone = null,
        string snapName = null,
        string format = null,
        int? bwlimit = null,
        long timeout = 300000,
        int wait = 500)
    {
        ArgumentNullException.ThrowIfNull(client);
        var vm = await client.GetVmAsync(vmIdOrName);
        return await CloneAsync(client, vm.Node, vm.VmType, vm.VmId, newVmId, name, description, pool,
                                targetNode, targetStorage, fullClone, snapName, format, bwlimit, timeout, wait);
    }

    /// <summary>
    /// Converts a QEMU VM or LXC container into a template, optionally stopping it first if running.
    /// </summary>
    /// <param name="client">The Proxmox VE client.</param>
    /// <param name="node">Node name.</param>
    /// <param name="vmType">Guest type (Qemu or Lxc).</param>
    /// <param name="vmId">VM or container ID.</param>
    /// <param name="disk">Optional specific disk slot to convert (QEMU only).</param>
    /// <param name="stopIfRunning">Stop the guest before converting if it is running or paused. Default false.</param>
    /// <param name="timeout">Timeout in milliseconds to wait if a background task UPID is returned. Default 60,000. 0 to not wait.</param>
    /// <param name="stopTimeout">Timeout in milliseconds to wait for the stop task if running. Default 120,000 (2 minutes).</param>
    /// <param name="wait">Polling interval in milliseconds when awaiting the task. Default 500.</param>
    /// <returns>The Result of the template conversion (or stop, if stopping failed).</returns>
    /// <exception cref="TimeoutException">Thrown when the stop or template task does not finish within timeout.</exception>
    /// <exception cref="PveResultException">Thrown when the stop or template task finishes with an error exit status.</exception>
    public static async Task<Result> ConvertToTemplateAsync(
        PveClient client,
        string node,
        VmType vmType,
        long vmId,
        string disk = null,
        bool stopIfRunning = false,
        long timeout = 60000,
        long stopTimeout = 120000,
        int wait = 500)
    {
        ArgumentNullException.ThrowIfNull(client);
        if (string.IsNullOrWhiteSpace(node)) { throw new ArgumentException("Node cannot be null or empty.", nameof(node)); }
        if (vmId <= 0) { throw new ArgumentOutOfRangeException(nameof(vmId), "VM ID must be greater than zero."); }

        if (vmType == VmType.Lxc && !string.IsNullOrWhiteSpace(disk))
        {
            throw new ArgumentException("Disk parameter is only supported for QEMU VMs.", nameof(disk));
        }

        node = node.Trim();

        if (stopIfRunning)
        {
            if (stopTimeout <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(stopTimeout), "Stop timeout must be greater than zero when stopIfRunning is enabled.");
            }

            var status = await client.GetVmStatusAsync(node, vmType, vmId);
            if (status != null && (status.IsRunning || status.IsPaused))
            {
                var stopResult = await VmHelper.ChangeStatusVmAsync(client, node, vmType, vmId, VmStatus.Stop);
                if (!stopResult.IsSuccessStatusCode)
                {
                    return stopResult;
                }

                await client.WaitAndCheckTaskAsync(stopResult, node, vmType, vmId, "Stop", wait, stopTimeout);
            }
        }

        var result = vmType switch
        {
            VmType.Qemu => await client.Nodes[node].Qemu[vmId].Template.Template(disk),
            VmType.Lxc => await client.Nodes[node].Lxc[vmId].Template.Template(),
            _ => throw new InvalidEnumArgumentException(nameof(vmType), (int)vmType, typeof(VmType)),
        };

        await client.WaitAndCheckTaskAsync(result, node, vmType, vmId, "Convert to template", wait, timeout);

        return result;
    }

    /// <summary>
    /// Converts a QEMU VM or LXC container into a template by resolving its node and type automatically from its VMID.
    /// </summary>
    /// <param name="client">The Proxmox VE client.</param>
    /// <param name="vmId">VM or container ID.</param>
    /// <param name="disk">Optional specific disk slot to convert (QEMU only).</param>
    /// <param name="stopIfRunning">Stop the guest before converting if it is running or paused. Default false.</param>
    /// <param name="timeout">Timeout in milliseconds to wait if a background task UPID is returned. Default 60,000. 0 to not wait.</param>
    /// <param name="stopTimeout">Timeout in milliseconds to wait for the stop task if running. Default 120,000 (2 minutes).</param>
    /// <param name="wait">Polling interval in milliseconds when awaiting the task. Default 500.</param>
    /// <returns>The Result of the template conversion (or stop, if stopping failed).</returns>
    public static async Task<Result> ConvertToTemplateAsync(
        PveClient client,
        long vmId,
        string disk = null,
        bool stopIfRunning = false,
        long timeout = 60000,
        long stopTimeout = 120000,
        int wait = 500)
    {
        ArgumentNullException.ThrowIfNull(client);
        var vm = await client.GetVmAsync(vmId);
        return await ConvertToTemplateAsync(client, vm.Node, vm.VmType, vm.VmId, disk, stopIfRunning, timeout, stopTimeout, wait);
    }

    /// <summary>
    /// Converts a QEMU VM or LXC container into a template by resolving its node and type automatically from its VMID or name.
    /// </summary>
    /// <param name="client">The Proxmox VE client.</param>
    /// <param name="vmIdOrName">VM or container ID or name.</param>
    /// <param name="disk">Optional specific disk slot to convert (QEMU only).</param>
    /// <param name="stopIfRunning">Stop the guest before converting if it is running or paused. Default false.</param>
    /// <param name="timeout">Timeout in milliseconds to wait if a background task UPID is returned. Default 60,000. 0 to not wait.</param>
    /// <param name="stopTimeout">Timeout in milliseconds to wait for the stop task if running. Default 120,000 (2 minutes).</param>
    /// <param name="wait">Polling interval in milliseconds when awaiting the task. Default 500.</param>
    /// <returns>The Result of the template conversion (or stop, if stopping failed).</returns>
    public static async Task<Result> ConvertToTemplateAsync(
        PveClient client,
        string vmIdOrName,
        string disk = null,
        bool stopIfRunning = false,
        long timeout = 60000,
        long stopTimeout = 120000,
        int wait = 500)
    {
        ArgumentNullException.ThrowIfNull(client);
        var vm = await client.GetVmAsync(vmIdOrName);
        return await ConvertToTemplateAsync(client, vm.Node, vm.VmType, vm.VmId, disk, stopIfRunning, timeout, stopTimeout, wait);
    }
}
