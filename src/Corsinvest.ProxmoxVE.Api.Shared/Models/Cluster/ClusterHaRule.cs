/*
 * SPDX-FileCopyrightText: Copyright Corsinvest Srl
 * SPDX-License-Identifier: MIT
 */

using Newtonsoft.Json;

namespace Corsinvest.ProxmoxVE.Api.Shared.Models.Cluster;

/// <summary>
/// Cluster HA Rule
/// </summary>
public class ClusterHaRule : ModelBase
{
    /// <summary>
    /// Rule
    /// </summary>
    [JsonProperty("rule")]
    public string Rule { get; set; }

    /// <summary>
    /// Type
    /// </summary>
    [JsonProperty("type")]
    public string Type { get; set; }

    /// <summary>
    /// HA resources of the rule (comma separated list, e.g. vm:100)
    /// </summary>
    [JsonProperty("resources")]
    public string Resources { get; set; }

    /// <summary>
    /// Nodes of a node affinity rule, with optional priority (e.g. node1:2,node2)
    /// </summary>
    [JsonProperty("nodes")]
    public string Nodes { get; set; }

    /// <summary>
    /// Affinity of a resource affinity rule (positive or negative)
    /// </summary>
    [JsonProperty("affinity")]
    public string Affinity { get; set; }

    /// <summary>
    /// Whether a node affinity rule allows only the listed nodes
    /// </summary>
    [JsonProperty("strict")]
    public bool? Strict { get; set; }

    /// <summary>
    /// Whether the rule is disabled
    /// </summary>
    [JsonProperty("disable")]
    public bool? Disable { get; set; }

    /// <summary>
    /// Comment
    /// </summary>
    [JsonProperty("comment")]
    public string Comment { get; set; }

    /// <summary>
    /// Order of the rule in the configuration
    /// </summary>
    [JsonProperty("order")]
    public int? Order { get; set; }

    /// <summary>
    /// Digest
    /// </summary>
    [JsonProperty("digest")]
    public string Digest { get; set; }
}
