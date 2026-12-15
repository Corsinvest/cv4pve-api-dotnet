/*
 * SPDX-FileCopyrightText: Copyright Corsinvest Srl
 * SPDX-License-Identifier: MIT
 */

using System.Net;
using Corsinvest.ProxmoxVE.Api.Extension.Utils;
using Corsinvest.ProxmoxVE.Api.Shared.Models.Vm;
using Xunit;

namespace Corsinvest.ProxmoxVE.Api.Extension.Tests;

/// <summary>
/// Unit tests for unified VM and container cloning and template helpers in <see cref="CloneHelper"/>
/// and <see cref="ClientExtension.GetNextVmIdAsync"/>.
/// </summary>
public class CloneHelperTests
{
    private const string UpidClone = "UPID:pve01:0001:qmclone:9000:root@pam:";
    private const string UpidTemplate = "UPID:pve01:0002:qmtemplate:100:root@pam:";
    private const string UpidStop = "UPID:pve01:0003:qmstop:100:root@pam:";
    private const string TaskFinishedOkJson = """{"data":{"status":"stopped","exitstatus":"OK"}}""";
    private const string VmStoppedStatusJson = """{"data":{"status":"stopped","qmpstatus":"stopped"}}""";
    private const string VmRunningStatusJson = """{"data":{"status":"running","qmpstatus":"running"}}""";
    private const string ClusterVmsJson = """{"data":[{"type":"qemu","vmid":9000,"node":"pve01","name":"ubuntu-template","status":"stopped"},{"type":"lxc","vmid":200,"node":"pve02","name":"ct-base","status":"stopped"}]}""";

    [Fact]
    public async Task GetNextVmIdAsync_ReturnsNextAvailableIntId()
    {
        var handler = new FakeHandler(req =>
        {
            if (req.RequestUri!.AbsolutePath.EndsWith("/cluster/nextid"))
            {
                return FakeHandler.Json(HttpStatusCode.OK, """{"data":"105"}""");
            }

            return FakeHandler.Json(HttpStatusCode.NotFound, "{}");
        });

        var client = FakeHandler.Client(handler);
        int nextId = await client.GetNextVmIdAsync();

        Assert.Equal(105, nextId);
    }

    [Fact]
    public async Task GetNextVmIdAsync_WithPreferredId_SendsVmidQueryParam()
    {
        HttpRequestMessage captured = null;
        var handler = new FakeHandler(req =>
        {
            captured = req;
            return FakeHandler.Json(HttpStatusCode.OK, """{"data":250}""");
        });

        var client = FakeHandler.Client(handler);
        int nextId = await client.GetNextVmIdAsync(vmId: 250);

        Assert.Equal(250, nextId);
        Assert.NotNull(captured);
        Assert.Contains("vmid=250", captured.RequestUri!.Query);
    }

    [Fact]
    public async Task GetNextVmIdAsync_ApiError_ThrowsPveResultException()
    {
        var handler = new FakeHandler(_ =>
            FakeHandler.Json(HttpStatusCode.BadRequest, """{"errors":{"vmid":"already exists"}}"""));

        var client = FakeHandler.Client(handler);

        await Assert.ThrowsAsync<PveResultException>(() => client.GetNextVmIdAsync(vmId: 100));
    }

    [Fact]
    public async Task CloneAsync_Qemu_AutoAllocatesNextVmId_AndAwaitsTask()
    {
        HttpRequestMessage cloneRequest = null;
        string cloneBody = null;
        var taskChecked = false;

        var handler = new FakeHandler(req =>
        {
            var path = req.RequestUri!.AbsolutePath;
            if (path.EndsWith("/cluster/nextid"))
            {
                return FakeHandler.Json(HttpStatusCode.OK, """{"data":"101"}""");
            }

            if (req.Method == HttpMethod.Post && path.EndsWith("/nodes/pve01/qemu/9000/clone"))
            {
                cloneRequest = req;
                cloneBody = req.Content?.ReadAsStringAsync().GetAwaiter().GetResult();
                return FakeHandler.Json(HttpStatusCode.OK, $$"""{"data":"{{UpidClone}}"}""");
            }

            if (path.Contains("/tasks/"))
            {
                taskChecked = true;
                return FakeHandler.Json(HttpStatusCode.OK, TaskFinishedOkJson);
            }

            return FakeHandler.Json(HttpStatusCode.NotFound, "{}");
        });

        var client = FakeHandler.Client(handler);
        var (newVmId, result) = await CloneHelper.CloneAsync(
            client,
            "pve01",
            VmType.Qemu,
            9000,
            name: "web-01",
            targetStorage: "local-zfs",
            fullClone: true,
            format: "qcow2",
            wait: 1,
            timeout: 5000);

        Assert.Equal(101, newVmId);
        Assert.True(result.IsSuccessStatusCode);
        Assert.True(taskChecked);
        Assert.NotNull(cloneRequest);
        Assert.NotNull(cloneBody);
        Assert.Contains("\"newid\":101", cloneBody);
        Assert.Contains("\"name\":\"web-01\"", cloneBody);
        Assert.Contains("\"storage\":\"local-zfs\"", cloneBody);
        Assert.Contains("\"full\":1", cloneBody);
        Assert.Contains("\"format\":\"qcow2\"", cloneBody);
    }

    [Fact]
    public async Task CloneAsync_Lxc_WithExplicitNewVmId_MapsNameToHostname()
    {
        var nextIdCalled = false;
        string cloneBody = null;

        var handler = new FakeHandler(req =>
        {
            var path = req.RequestUri!.AbsolutePath;
            if (path.EndsWith("/cluster/nextid"))
            {
                nextIdCalled = true;
                return FakeHandler.Json(HttpStatusCode.OK, """{"data":"999"}""");
            }

            if (path.EndsWith("/nodes/pve01/lxc/200/config"))
            {
                return FakeHandler.Json(HttpStatusCode.OK, """{"data":{"template":1}}""");
            }

            if (req.Method == HttpMethod.Post && path.EndsWith("/nodes/pve01/lxc/200/clone"))
            {
                cloneBody = req.Content?.ReadAsStringAsync().GetAwaiter().GetResult();
                return FakeHandler.Json(HttpStatusCode.OK, $$"""{"data":"{{UpidClone}}"}""");
            }

            if (path.Contains("/tasks/"))
            {
                return FakeHandler.Json(HttpStatusCode.OK, TaskFinishedOkJson);
            }

            return FakeHandler.Json(HttpStatusCode.NotFound, "{}");
        });

        var client = FakeHandler.Client(handler);
        var (newVmId, result) = await CloneHelper.CloneAsync(
            client,
            "pve01",
            VmType.Lxc,
            200,
            newVmId: 205,
            name: "ct-app",
            fullClone: false,
            wait: 1,
            timeout: 5000);

        Assert.False(nextIdCalled);
        Assert.Equal(205, newVmId);
        Assert.True(result.IsSuccessStatusCode);
        Assert.NotNull(cloneBody);
        Assert.Contains("\"newid\":205", cloneBody);
        Assert.Contains("\"hostname\":\"ct-app\"", cloneBody);
        Assert.Contains("\"full\":0", cloneBody);
    }

    [Fact]
    public async Task CloneAsync_LinkedClone_NotTemplate_ThrowsInvalidOperationException()
    {
        var cloneCalled = false;
        var handler = new FakeHandler(req =>
        {
            var path = req.RequestUri!.AbsolutePath;
            if (path.EndsWith("/nodes/pve01/qemu/9000/config"))
            {
                return FakeHandler.Json(HttpStatusCode.OK, """{"data":{"template":0}}""");
            }

            if (path.EndsWith("/clone"))
            {
                cloneCalled = true;
            }

            return FakeHandler.Json(HttpStatusCode.NotFound, "{}");
        });

        var client = FakeHandler.Client(handler);

        await Assert.ThrowsAsync<InvalidOperationException>(() => CloneHelper.CloneAsync(
            client,
            "pve01",
            VmType.Qemu,
            9000,
            newVmId: 102,
            fullClone: false));

        Assert.False(cloneCalled);
    }

    [Fact]
    public async Task CloneAsync_ByVmId_ResolvesNodeAndTypeAutomatically()
    {
        HttpRequestMessage cloneRequest = null;
        var handler = new FakeHandler(req =>
        {
            var path = req.RequestUri!.AbsolutePath;
            if (path.EndsWith("/cluster/resources"))
            {
                return FakeHandler.Json(HttpStatusCode.OK, ClusterVmsJson);
            }

            if (req.Method == HttpMethod.Post && path.EndsWith("/nodes/pve01/qemu/9000/clone"))
            {
                cloneRequest = req;
                return FakeHandler.Json(HttpStatusCode.OK, $$"""{"data":"{{UpidClone}}"}""");
            }

            if (path.Contains("/tasks/"))
            {
                return FakeHandler.Json(HttpStatusCode.OK, TaskFinishedOkJson);
            }

            return FakeHandler.Json(HttpStatusCode.NotFound, "{}");
        });

        var client = FakeHandler.Client(handler);
        var (newVmId, result) = await CloneHelper.CloneAsync(client, 9000, newVmId: 106, name: "web-02", wait: 1, timeout: 5000);

        Assert.Equal(106, newVmId);
        Assert.True(result.IsSuccessStatusCode);
        Assert.NotNull(cloneRequest);
    }

    [Fact]
    public async Task CloneAsync_ByName_ResolvesNodeAndTypeAutomatically()
    {
        HttpRequestMessage cloneRequest = null;
        var handler = new FakeHandler(req =>
        {
            var path = req.RequestUri!.AbsolutePath;
            if (path.EndsWith("/cluster/resources"))
            {
                return FakeHandler.Json(HttpStatusCode.OK, ClusterVmsJson);
            }

            if (req.Method == HttpMethod.Post && path.EndsWith("/nodes/pve02/lxc/200/clone"))
            {
                cloneRequest = req;
                return FakeHandler.Json(HttpStatusCode.OK, $$"""{"data":"{{UpidClone}}"}""");
            }

            if (path.Contains("/tasks/"))
            {
                return FakeHandler.Json(HttpStatusCode.OK, TaskFinishedOkJson);
            }

            return FakeHandler.Json(HttpStatusCode.NotFound, "{}");
        });

        var client = FakeHandler.Client(handler);
        var (newVmId, result) = await CloneHelper.CloneAsync(client, "ct-base", newVmId: 206, name: "ct-02", wait: 1, timeout: 5000);

        Assert.Equal(206, newVmId);
        Assert.True(result.IsSuccessStatusCode);
        Assert.NotNull(cloneRequest);
    }

    [Fact]
    public async Task CloneAsync_Lxc_WithFormat_ThrowsArgumentException()
    {
        var client = FakeHandler.Client(new FakeHandler(_ => FakeHandler.Json(HttpStatusCode.OK, "{}")));

        await Assert.ThrowsAsync<ArgumentException>(() => CloneHelper.CloneAsync(
            client,
            "pve01",
            VmType.Lxc,
            200,
            newVmId: 205,
            format: "qcow2"));
    }

    [Fact]
    public async Task CloneAsync_ApiFailure_ReturnsFailureWithoutPollingTask()
    {
        var taskChecked = false;
        var handler = new FakeHandler(req =>
        {
            var path = req.RequestUri!.AbsolutePath;
            if (path.EndsWith("/nodes/pve01/qemu/9000/clone"))
            {
                return FakeHandler.Json(HttpStatusCode.InternalServerError, """{"data":null}""");
            }

            if (path.Contains("/tasks/"))
            {
                taskChecked = true;
            }

            return FakeHandler.Json(HttpStatusCode.NotFound, "{}");
        });

        var client = FakeHandler.Client(handler);
        var (newVmId, result) = await CloneHelper.CloneAsync(
            client,
            "pve01",
            VmType.Qemu,
            9000,
            newVmId: 102,
            wait: 1,
            timeout: 5000);

        Assert.Equal(102, newVmId);
        Assert.False(result.IsSuccessStatusCode);
        Assert.False(taskChecked);
    }

    [Fact]
    public async Task CloneAsync_TaskNonOkExitStatus_ThrowsPveResultException()
    {
        var handler = new FakeHandler(req =>
        {
            var path = req.RequestUri!.AbsolutePath;
            if (path.EndsWith("/nodes/pve01/qemu/9000/clone"))
            {
                return FakeHandler.Json(HttpStatusCode.OK, $$"""{"data":"{{UpidClone}}"}""");
            }

            if (path.Contains("/tasks/"))
            {
                return FakeHandler.Json(HttpStatusCode.OK, """{"data":{"status":"stopped","exitstatus":"storage 'fast-nvme' is not available"}}""");
            }

            return FakeHandler.Json(HttpStatusCode.NotFound, "{}");
        });

        var client = FakeHandler.Client(handler);

        await Assert.ThrowsAsync<PveResultException>(() => CloneHelper.CloneAsync(
            client,
            "pve01",
            VmType.Qemu,
            9000,
            newVmId: 102,
            wait: 1,
            timeout: 5000));
    }

    [Fact]
    public async Task CloneAsync_TaskTimeout_ThrowsTimeoutException()
    {
        var handler = new FakeHandler(req =>
        {
            var path = req.RequestUri!.AbsolutePath;
            if (path.EndsWith("/nodes/pve01/qemu/9000/clone"))
            {
                return FakeHandler.Json(HttpStatusCode.OK, $$"""{"data":"{{UpidClone}}"}""");
            }

            if (path.Contains("/tasks/"))
            {
                return FakeHandler.Json(HttpStatusCode.OK, """{"data":{"status":"running"}}""");
            }

            return FakeHandler.Json(HttpStatusCode.NotFound, "{}");
        });

        var client = FakeHandler.Client(handler);

        await Assert.ThrowsAsync<TimeoutException>(() => CloneHelper.CloneAsync(
            client,
            "pve01",
            VmType.Qemu,
            9000,
            newVmId: 102,
            wait: 10,
            timeout: 30));
    }

    [Fact]
    public async Task CloneAsync_ZeroTimeout_ReturnsImmediatelyWithoutPollingTask()
    {
        var taskChecked = false;
        var handler = new FakeHandler(req =>
        {
            var path = req.RequestUri!.AbsolutePath;
            if (req.Method == HttpMethod.Post && path.EndsWith("/nodes/pve01/qemu/9000/clone"))
            {
                return FakeHandler.Json(HttpStatusCode.OK, $$"""{"data":"{{UpidClone}}"}""");
            }

            if (path.Contains("/tasks/"))
            {
                taskChecked = true;
            }

            return FakeHandler.Json(HttpStatusCode.NotFound, "{}");
        });

        var client = FakeHandler.Client(handler);
        var (newVmId, result) = await CloneHelper.CloneAsync(
            client,
            "pve01",
            VmType.Qemu,
            9000,
            newVmId: 103,
            timeout: 0);

        Assert.Equal(103, newVmId);
        Assert.True(result.IsSuccessStatusCode);
        Assert.False(taskChecked);
    }

    [Fact]
    public async Task CloneAsync_TaskWarningsExitStatus_Succeeds()
    {
        var handler = new FakeHandler(req =>
        {
            var path = req.RequestUri!.AbsolutePath;
            if (req.Method == HttpMethod.Post && path.EndsWith("/nodes/pve01/qemu/9000/clone"))
            {
                return FakeHandler.Json(HttpStatusCode.OK, $$"""{"data":"{{UpidClone}}"}""");
            }

            if (path.Contains("/tasks/"))
            {
                return FakeHandler.Json(HttpStatusCode.OK, """{"data":{"status":"stopped","exitstatus":"WARNINGS: 1"}}""");
            }

            return FakeHandler.Json(HttpStatusCode.NotFound, "{}");
        });

        var client = FakeHandler.Client(handler);
        var (newVmId, result) = await CloneHelper.CloneAsync(
            client,
            "pve01",
            VmType.Qemu,
            9000,
            newVmId: 104,
            wait: 1,
            timeout: 5000);

        Assert.Equal(104, newVmId);
        Assert.True(result.IsSuccessStatusCode);
    }

    [Fact]
    public async Task ConvertToTemplateAsync_Qemu_WithTaskUpid_AwaitsAndVerifiesTask()
    {
        var taskChecked = false;
        var handler = new FakeHandler(req =>
        {
            var path = req.RequestUri!.AbsolutePath;
            if (path.EndsWith("/status/current"))
            {
                return FakeHandler.Json(HttpStatusCode.OK, VmStoppedStatusJson);
            }

            if (req.Method == HttpMethod.Post && path.EndsWith("/nodes/pve01/qemu/100/template"))
            {
                return FakeHandler.Json(HttpStatusCode.OK, $$"""{"data":"{{UpidTemplate}}"}""");
            }

            if (path.Contains("/tasks/"))
            {
                taskChecked = true;
                return FakeHandler.Json(HttpStatusCode.OK, TaskFinishedOkJson);
            }

            return FakeHandler.Json(HttpStatusCode.NotFound, "{}");
        });

        var client = FakeHandler.Client(handler);
        var result = await CloneHelper.ConvertToTemplateAsync(client, "pve01", VmType.Qemu, 100, wait: 1, timeout: 5000);

        Assert.True(result.IsSuccessStatusCode);
        Assert.True(taskChecked);
    }

    [Fact]
    public async Task ConvertToTemplateAsync_RunningVm_StopsFirstThenConverts()
    {
        var calls = new List<string>();
        var handler = new FakeHandler(req =>
        {
            var path = req.RequestUri!.AbsolutePath;
            if (path.EndsWith("/status/current"))
            {
                return FakeHandler.Json(HttpStatusCode.OK, VmRunningStatusJson);
            }

            if (req.Method == HttpMethod.Post && path.EndsWith("/status/stop"))
            {
                calls.Add("stop");
                return FakeHandler.Json(HttpStatusCode.OK, $$"""{"data":"{{UpidStop}}"}""");
            }

            if (req.Method == HttpMethod.Post && path.EndsWith("/nodes/pve01/qemu/100/template"))
            {
                calls.Add("template");
                return FakeHandler.Json(HttpStatusCode.OK, """{"data":null}""");
            }

            if (path.Contains("/tasks/"))
            {
                return FakeHandler.Json(HttpStatusCode.OK, TaskFinishedOkJson);
            }

            return FakeHandler.Json(HttpStatusCode.NotFound, "{}");
        });

        var client = FakeHandler.Client(handler);
        var result = await CloneHelper.ConvertToTemplateAsync(client, "pve01", VmType.Qemu, 100, stopIfRunning: true, wait: 1, timeout: 5000, stopTimeout: 5000);

        Assert.True(result.IsSuccessStatusCode);
        Assert.Equal(["stop", "template"], calls);
    }

    [Fact]
    public async Task ConvertToTemplateAsync_RunningVm_StopFails_AbortsWithoutConverting()
    {
        var templateCalled = false;
        var handler = new FakeHandler(req =>
        {
            var path = req.RequestUri!.AbsolutePath;
            if (path.EndsWith("/status/current"))
            {
                return FakeHandler.Json(HttpStatusCode.OK, VmRunningStatusJson);
            }

            if (req.Method == HttpMethod.Post && path.EndsWith("/status/stop"))
            {
                return FakeHandler.Json(HttpStatusCode.InternalServerError, """{"data":null}""");
            }

            if (path.EndsWith("/template"))
            {
                templateCalled = true;
            }

            return FakeHandler.Json(HttpStatusCode.NotFound, "{}");
        });

        var client = FakeHandler.Client(handler);
        var result = await CloneHelper.ConvertToTemplateAsync(client, "pve01", VmType.Qemu, 100, stopIfRunning: true, wait: 1, timeout: 5000);

        Assert.False(result.IsSuccessStatusCode);
        Assert.False(templateCalled);
    }

    [Fact]
    public async Task ConvertToTemplateAsync_RunningVm_StopReturnsNoTask_ThrowsWithoutConverting()
    {
        var templateCalled = false;
        var handler = new FakeHandler(req =>
        {
            var path = req.RequestUri!.AbsolutePath;
            if (path.EndsWith("/status/current"))
            {
                return FakeHandler.Json(HttpStatusCode.OK, VmRunningStatusJson);
            }

            if (req.Method == HttpMethod.Post && path.EndsWith("/status/stop"))
            {
                return FakeHandler.Json(HttpStatusCode.OK, """{"data":null}""");
            }

            if (path.EndsWith("/template"))
            {
                templateCalled = true;
            }

            return FakeHandler.Json(HttpStatusCode.NotFound, "{}");
        });

        var client = FakeHandler.Client(handler);
        await Assert.ThrowsAsync<PveResultException>(() =>
            CloneHelper.ConvertToTemplateAsync(client, "pve01", VmType.Qemu, 100, stopIfRunning: true, wait: 1, timeout: 5000));

        Assert.False(templateCalled);
    }

    [Fact]
    public async Task ConvertToTemplateAsync_ByVmId_ResolvesNodeAndTypeAutomatically()
    {
        HttpRequestMessage templateRequest = null;
        var handler = new FakeHandler(req =>
        {
            var path = req.RequestUri!.AbsolutePath;
            if (path.EndsWith("/cluster/resources"))
            {
                return FakeHandler.Json(HttpStatusCode.OK, ClusterVmsJson);
            }

            if (path.EndsWith("/status/current"))
            {
                return FakeHandler.Json(HttpStatusCode.OK, VmStoppedStatusJson);
            }

            if (req.Method == HttpMethod.Post && path.EndsWith("/nodes/pve02/lxc/200/template"))
            {
                templateRequest = req;
                return FakeHandler.Json(HttpStatusCode.OK, """{"data":null}""");
            }

            return FakeHandler.Json(HttpStatusCode.NotFound, "{}");
        });

        var client = FakeHandler.Client(handler);
        var result = await CloneHelper.ConvertToTemplateAsync(client, 200, wait: 1, timeout: 5000);

        Assert.True(result.IsSuccessStatusCode);
        Assert.NotNull(templateRequest);
    }

    [Fact]
    public async Task ConvertToTemplateAsync_Lxc_WithNullData_CompletesWithoutPollingTask()
    {
        var taskChecked = false;
        var handler = new FakeHandler(req =>
        {
            var path = req.RequestUri!.AbsolutePath;
            if (req.Method == HttpMethod.Post && path.EndsWith("/nodes/pve01/lxc/200/template"))
            {
                return FakeHandler.Json(HttpStatusCode.OK, """{"data":null}""");
            }

            if (path.Contains("/tasks/"))
            {
                taskChecked = true;
            }

            return FakeHandler.Json(HttpStatusCode.NotFound, "{}");
        });

        var client = FakeHandler.Client(handler);
        var result = await CloneHelper.ConvertToTemplateAsync(client, "pve01", VmType.Lxc, 200, stopIfRunning: false, wait: 1, timeout: 5000);

        Assert.True(result.IsSuccessStatusCode);
        Assert.False(taskChecked);
    }

    [Fact]
    public async Task ConvertToTemplateAsync_Lxc_WithDisk_ThrowsArgumentException()
    {
        var client = FakeHandler.Client(new FakeHandler(_ => FakeHandler.Json(HttpStatusCode.OK, "{}")));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            CloneHelper.ConvertToTemplateAsync(client, "pve01", VmType.Lxc, 200, disk: "rootfs"));
    }

    [Fact]
    public async Task ConvertToTemplateAsync_DefaultStopIfRunningIsFalse_DoesNotCheckOrStopVm()
    {
        var statusChecked = false;
        var handler = new FakeHandler(req =>
        {
            var path = req.RequestUri!.AbsolutePath;
            if (path.EndsWith("/status/current"))
            {
                statusChecked = true;
            }

            if (req.Method == HttpMethod.Post && path.EndsWith("/nodes/pve01/qemu/100/template"))
            {
                return FakeHandler.Json(HttpStatusCode.OK, """{"data":null}""");
            }

            return FakeHandler.Json(HttpStatusCode.NotFound, "{}");
        });

        var client = FakeHandler.Client(handler);
        var result = await CloneHelper.ConvertToTemplateAsync(client, "pve01", VmType.Qemu, 100, wait: 1, timeout: 5000);

        Assert.True(result.IsSuccessStatusCode);
        Assert.False(statusChecked);
    }
}
