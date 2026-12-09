/*
 * SPDX-FileCopyrightText: Copyright Corsinvest Srl
 * SPDX-License-Identifier: MIT
 */

using Newtonsoft.Json;

namespace Corsinvest.ProxmoxVE.Api.Shared.Models.Cluster;

/// <summary>
/// Status
/// </summary>
public class ClusterStatus : ModelBase
{
    /// <summary>
    /// Name
    /// </summary>
    [JsonProperty("name")]
    public string Name { get; set; }

    /// <summary>
    /// Tape
    /// </summary>
    [JsonProperty("type")]
    public string Type { get; set; }

    /// <summary>
    /// Nodes
    /// </summary>
    [JsonProperty("nodes")]
    public int Nodes { get; set; }

    /// <summary>
    /// Version
    /// </summary>
    [JsonProperty("version")]
    public int Version { get; set; }

    /// <summary>
    /// Quorate
    /// </summary>
    [JsonProperty("quorate")]
    public int Quorate { get; set; }

    /// <summary>
    /// Id
    /// </summary>
    [JsonProperty("id")]
    public string Id { get; set; }

    /// <summary>
    /// Level
    /// </summary>
    [JsonProperty("level")]
    public string Level { get; set; }

    /// <summary>
    /// IpAddress
    /// </summary>
    [JsonProperty("ip")]
    public string IpAddress { get; set; }

    /// <summary>
    /// Local
    /// </summary>
    [JsonProperty("local")]
    public int? Local { get; set; }

    /// <summary>
    /// Node id
    /// </summary>
    [JsonProperty("nodeid")]
    public int? NodeId { get; set; }

    /// <summary>
    /// Is Online
    /// </summary>
    [JsonProperty("online")]
    public bool IsOnline { get; set; }

    /// <summary>
    /// Expected votes for quorum (Corosync). Only present on cluster-type entries.
    /// </summary>
    [JsonProperty("expected_votes")]
    public int? ExpectedVotes { get; set; }

    /// <summary>
    /// Random identifier of the cluster. A standalone node reports its own identifier on its node entry. Requires PVE 9.3+.
    /// </summary>
    [JsonProperty("cluster-id")]
    public string ClusterId { get; set; }
}
