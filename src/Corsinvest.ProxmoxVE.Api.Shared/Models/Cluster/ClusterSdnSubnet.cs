/*
 * SPDX-FileCopyrightText: Copyright Corsinvest Srl
 * SPDX-License-Identifier: MIT
 */

using Newtonsoft.Json;

namespace Corsinvest.ProxmoxVE.Api.Shared.Models.Cluster;

/// <summary>
/// Cluster SDN Subnet
/// </summary>
public class ClusterSdnSubnet : ModelBase
{
    /// <summary>
    /// Subnet identifier (e.g. 10.0.0.0/24)
    /// </summary>
    [JsonProperty("subnet")]
    public string Subnet { get; set; }

    /// <summary>
    /// Type
    /// </summary>
    [JsonProperty("type")]
    public string Type { get; set; }

    /// <summary>
    /// VNet this subnet belongs to
    /// </summary>
    [JsonProperty("vnet")]
    public string Vnet { get; set; }

    /// <summary>
    /// Subnet gateway
    /// </summary>
    [JsonProperty("gateway")]
    public string Gateway { get; set; }

    /// <summary>
    /// DHCP DNS server IP
    /// </summary>
    [JsonProperty("dhcp-dns-server")]
    public string DhcpDnsServer { get; set; }

    /// <summary>
    /// DNS zone prefix
    /// </summary>
    [JsonProperty("dnszoneprefix")]
    public string DnsZonePrefix { get; set; }

    /// <summary>
    /// Enable masquerade (SNAT) for this subnet
    /// </summary>
    [JsonProperty("snat")]
    public bool? Snat { get; set; }

    /// <summary>
    /// Digest
    /// </summary>
    [JsonProperty("digest")]
    public string Digest { get; set; }

    /// <summary>
    /// Subnet id (zone-network-mask)
    /// </summary>
    [JsonProperty("id")]
    public string Id { get; set; }

    /// <summary>
    /// Subnet in CIDR notation
    /// </summary>
    [JsonProperty("cidr")]
    public string Cidr { get; set; }

    /// <summary>
    /// Network address
    /// </summary>
    [JsonProperty("network")]
    public string Network { get; set; }

    /// <summary>
    /// Network mask length
    /// </summary>
    [JsonProperty("mask")]
    public string Mask { get; set; }

    /// <summary>
    /// Zone of the VNet
    /// </summary>
    [JsonProperty("zone")]
    public string Zone { get; set; }

    /// <summary>
    /// DHCP ranges
    /// </summary>
    [JsonProperty("dhcp-range")]
    public IEnumerable<object> DhcpRange { get; set; } = [];
}
