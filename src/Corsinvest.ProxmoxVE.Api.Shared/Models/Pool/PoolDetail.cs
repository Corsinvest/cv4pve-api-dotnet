/*
 * SPDX-FileCopyrightText: Copyright Corsinvest Srl
 * SPDX-License-Identifier: MIT
 */

using Corsinvest.ProxmoxVE.Api.Shared.Models.Cluster;
using Newtonsoft.Json;

namespace Corsinvest.ProxmoxVE.Api.Shared.Models.Pool;

/// <summary>
/// Pool detail
/// </summary>
public class PoolDetail : ModelBase
{
    /// <summary>
    /// Comment
    /// </summary>
    [JsonProperty("comment")]
    public string Comment { get; set; }

    /// <summary>
    /// Pool id
    /// </summary>
    [JsonProperty("poolid")]
    public string PoolId { get; set; }

    /// <summary>
    /// Id
    /// </summary>
    [JsonProperty("members")]
    public IEnumerable<ClusterResource> Members { get; set; } = [];
}
