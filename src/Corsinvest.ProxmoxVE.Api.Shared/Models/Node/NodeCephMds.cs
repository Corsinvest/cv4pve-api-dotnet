/*
 * SPDX-FileCopyrightText: Copyright Corsinvest Srl
 * SPDX-License-Identifier: MIT
 */

using Newtonsoft.Json;

namespace Corsinvest.ProxmoxVE.Api.Shared.Models.Node;

/// <summary>
/// Node Ceph MDS
/// </summary>
public class NodeCephMds : ModelBase
{
    /// <summary>
    /// Name
    /// </summary>
    [JsonProperty("name")]
    public string Name { get; set; }

    /// <summary>
    /// State
    /// </summary>
    [JsonProperty("state")]
    public string State { get; set; }

    /// <summary>
    /// Address
    /// </summary>
    [JsonProperty("addr")]
    public string Addr { get; set; }

    /// <summary>
    /// Host
    /// </summary>
    [JsonProperty("host")]
    public string Host { get; set; }

    /// <summary>
    /// Rank
    /// </summary>
    [JsonProperty("rank")]
    public int? Rank { get; set; }

    /// <summary>
    /// Standby replay
    /// </summary>
    [JsonProperty("standby_replay")]
    public bool? StandbyReplay { get; set; }

    /// <summary>
    /// Full Ceph version string of the MDS daemon.
    /// </summary>
    [JsonProperty("ceph_version")]
    public string CephVersion { get; set; }

    /// <summary>
    /// Short Ceph version string of the MDS daemon (e.g. '19.2.0').
    /// </summary>
    [JsonProperty("ceph_version_short")]
    public string CephVersionShort { get; set; }

    /// <summary>
    /// Set when the MDS's data directory exists on this node.
    /// </summary>
    [JsonProperty("direxists")]
    public bool? DirExists { get; set; }

    /// <summary>
    /// Set if a ceph-mds@&lt;id&gt; systemd unit is enabled on the hosting node.
    /// </summary>
    [JsonProperty("service")]
    public bool? Service { get; set; }

    /// <summary>
    /// Name of the CephFS this MDS is bound to; absent or null for standby MDSes not currently serving a rank.
    /// </summary>
    [JsonProperty("fs_name")]
    public string FsName { get; set; }
}
