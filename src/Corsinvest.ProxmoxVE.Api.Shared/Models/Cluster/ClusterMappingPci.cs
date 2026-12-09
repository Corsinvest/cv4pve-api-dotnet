/*
 * SPDX-FileCopyrightText: Copyright Corsinvest Srl
 * SPDX-License-Identifier: MIT
 */

using Newtonsoft.Json;

namespace Corsinvest.ProxmoxVE.Api.Shared.Models.Cluster;

/// <summary>
/// Cluster Mapping PCI
/// </summary>
public class ClusterMappingPci : ModelBase
{
    /// <summary>
    /// Id
    /// </summary>
    [JsonProperty("id")]
    public string Id { get; set; }

    /// <summary>
    /// Description
    /// </summary>
    [JsonProperty("description")]
    public string Description { get; set; }

    /// <summary>
    /// Map
    /// </summary>
    [JsonProperty("map")]
    public IEnumerable<string> Map { get; set; } = [];

    /// <summary>
    /// Checks
    /// </summary>
    [JsonProperty("checks")]
    public IEnumerable<object> Checks { get; set; } = [];

    /// <summary>
    /// Mapping type
    /// </summary>
    [JsonProperty("type")]
    public string Type { get; set; }

    /// <summary>
    /// Digest
    /// </summary>
    [JsonProperty("digest")]
    public string Digest { get; set; }
}
