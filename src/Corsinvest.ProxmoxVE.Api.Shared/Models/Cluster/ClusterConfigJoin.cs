/*
 * SPDX-FileCopyrightText: Copyright Corsinvest Srl
 * SPDX-License-Identifier: MIT
 */

using Newtonsoft.Json;

namespace Corsinvest.ProxmoxVE.Api.Shared.Models.Cluster;

/// <summary>
/// Cluster Config Join
/// </summary>
public class ClusterConfigJoin : ModelBase
{
    /// <summary>
    /// ConfigDigest
    /// </summary>
    [JsonProperty("config_digest")]
    public string ConfigDigest { get; set; }

    /// <summary>
    /// Nodes
    /// </summary>
    [JsonProperty("nodelist")]
    public IEnumerable<Node> Nodes { get; set; } = [];

    /// <summary>
    /// Preferred Node
    /// </summary>
    [JsonProperty("preferred_node")]
    public string PreferredNode { get; set; }

    /// <summary>
    /// Totem
    /// </summary>
    [JsonProperty("totem")]
    public ClusterConfigTotem Totem { get; set; }

    /// <summary>
    /// The highest Proxmox VE manager version of all cluster nodes.
    /// </summary>
    [JsonProperty("pve-version")]
    public string PveVersion { get; set; }

    /// <summary>
    /// Node
    /// </summary>
    public class Node : ClusterConfigNode
    {
        /// <summary>
        /// Pve Address
        /// </summary>
        [JsonProperty("pve_addr")]
        public string PveAddress { get; set; }

        /// <summary>
        /// Pve Fingerprint
        /// </summary>
        [JsonProperty("pve_fp")]
        public string PveFingerprint { get; set; }
    }
}
