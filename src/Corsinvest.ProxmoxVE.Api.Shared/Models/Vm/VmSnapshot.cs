/*
 * SPDX-FileCopyrightText: Copyright Corsinvest Srl
 * SPDX-License-Identifier: MIT
 */

using System.ComponentModel.DataAnnotations;
using Corsinvest.ProxmoxVE.Api.Shared.Utils;
using Newtonsoft.Json;

namespace Corsinvest.ProxmoxVE.Api.Shared.Models.Vm;

/// <summary>
/// Snapshot data
/// </summary>
public class VmSnapshot : ModelBase
{
    private long _time;
    private string _parent;

    /// <summary>
    /// Time
    /// </summary>
    [JsonProperty("snaptime")]
    [DisplayFormat(DataFormatString = FormatHelper.DataFormatUnixTime)]
    public long Time
    {
        get => _time == 0 ? DateTimeOffset.Now.ToUnixTimeSeconds() : _time;
        set => _time = value;
    }

    /// <summary>
    /// Time
    /// </summary>
    public DateTime Date => DateTimeOffset.FromUnixTimeSeconds(Time).DateTime;

    /// <summary>
    /// Parent
    /// </summary>
    [JsonProperty("parent")]
    public string Parent
    {
        get => string.IsNullOrWhiteSpace(_parent) ? "no-parent" : _parent;
        set => _parent = value;
    }

    /// <summary>
    /// Name
    /// </summary>
    [JsonProperty("name")]
    public string Name { get; set; }

    /// <summary>
    /// Description
    /// </summary>
    [JsonProperty("description")]
    public string Description { get; set; }

    /// <summary>
    /// Vm status
    /// </summary>
    [JsonProperty("vmstate")]
    public bool VmStatus { get; set; }

    /// <summary>
    /// Whether the guest is running (only on the "current" entry)
    /// </summary>
    [JsonProperty("running")]
    public bool Running { get; set; }

    /// <summary>
    /// Digest
    /// </summary>
    [JsonProperty("digest")]
    public string Digest { get; set; }
}
