/*
 * SPDX-FileCopyrightText: Copyright Corsinvest Srl
 * SPDX-License-Identifier: MIT
 */

using Newtonsoft.Json;

namespace Corsinvest.ProxmoxVE.Api.Shared.Models.Node;

/// <summary>
/// Node version
/// </summary>
public class NodeVersion : ModelBase
{
    /// <summary>
    /// Repository id
    /// </summary>
    [JsonProperty("repoid")]
    public string RepositoryId { get; set; }

    /// <summary>
    /// Release
    /// </summary>
    [JsonProperty("release")]
    public string Release { get; set; }

    /// <summary>
    /// Version
    /// </summary>
    [JsonProperty("version")]
    public string Version { get; set; }

    /// <summary>
    /// The default console viewer to use.
    /// </summary>
    [JsonProperty("console")]
    public string Console { get; set; }

    /// <summary>
    /// A string generated from UI package versions, to detect changes.
    /// </summary>
    [JsonProperty("ui-version")]
    public string UiVersion { get; set; }

    /// <summary>
    /// Is equal
    /// </summary>
    /// <param name="version"></param>
    public bool IsEqual(NodeVersion version)
    => Version == version.Version
       && Release == version.Release
       && RepositoryId == version.RepositoryId;
}
