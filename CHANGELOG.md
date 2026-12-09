# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/).
The major and minor version follow Proxmox VE (9.2.x targets Proxmox VE 9.2); the patch number can include breaking changes, listed under "Changed (breaking)".

## [9.3.0] - 2026-12-09

### Added
- Api: client regenerated from the Proxmox VE 9.3 API
  - `Plugins` root: `/plugins/storage` (storage plugin list and detail)
  - Cluster: `Multipath` (overrides, WWID entries) and `San` (status)
  - Node: `San` (iSCSI status and targets, LUNs, NVMe-oF status and controllers), `Scan.Nvmeof`, `AccessLog` (with stats), `Maintenance` (set)
  - Node APT: `History`, `Termlog`, `InstalledChangelog`, `TransactionChangelogs`, `UpdateChangelogs`
  - QEMU guest agent: `GetCpustats`, `GetDisks`, `GetDiskstats`, `GetLoad`
  - New optional parameters: `skip_config_check` (HA, QEMU and LXC migrate), `sync_time_on_resume` (QEMU start, resume, snapshot rollback), `allow_identity_mismatch` (QEMU and LXC create), `allow_new_uid` (remote migrate), `skip_freeze_fs` (replication), `ct_zone`, `dedicated_vrf`, `route` (SDN zones), `zone` (SDN fabrics), `ip_forward`, `vrf` (node network), `managed_multipath`, `on_volume_remove`, `fast_io_fail_tmo`, `portals`, `subsysnqn` (storage), `digest` (storage delete), `expression`, `migrate_to_expression` (notification matchers), `token_policy` (cluster options), `noautoscale` (Ceph flags), `network` (pools)
- Extension: the `type` filter of pools accepts `network`, the one of storage `nvmeof`
- Shared: model properties checked against the answers of Proxmox VE 9.3.1
  - `ClusterHaRule`: `Resources`, `Nodes`, `Affinity`, `Strict`, `Disable`, `Comment`, `Order`, `Digest`
  - `ClusterSdnSubnet`: `Id`, `Cidr`, `Network`, `Mask`, `Zone`, `DhcpRange`
  - Guest identity: `Uid` on `ClusterResource`, `VmQemuStatusCurrent`, `VmLxcStatusCurrent`; `RegistrationTime` (`rtime`) on `ClusterResource`
  - `ClusterStatus.ClusterId`, `ClusterHaStatusCurrent.ArmedState` and `AutoRebalance`, `ClusterConfigNode.Ring0Address`, `ClusterConfigTotem.TokenCoefficient`, `ClusterConfigJoin.PveVersion`
  - `NodeStorageContent.VolumeType` (`vtype`: `vm-vol`, `vm-state`, `ct-vol`) and `Subtype`, `NodeRrdData.MemoryAvailable` and `ArcSize`, `NodeVersion.UiVersion`, `NodeCapabilitiesQemuCpu.Abstract`, `NodeTask.Saved`
  - `VmSnapshot.Running` and `Digest`, `StorageItem.Priority`, `PoolDetail.PoolId`, `Type` and `Digest` on mappings, realm sync jobs and IPAMs, `NodeAptRepositories.Digest`
  - `PressureCpuFull` moved from `NodeVmQemu` to `NodeVmBase`: containers report it too
  - Ceph: `CephVersion`, `CephVersionShort`, `DirExists`, `Service` on `NodeCephMds` and `NodeCephMgr`, `FsName` on `NodeCephMds`, `CephVersionShort` and `DirExists` on `NodeCephMon`, `DataPools`, `DataPoolIds`, `MetadataPoolId` on `NodeCephFs`, `ApplicationMetadata` and `AutoscaleStatus` on `NodeCephPool`
  - `StorageItem`: `VgName`, `FsName`, `Fuse`, `IsMountpoint`; `ClusterSdnDns`: `Url`, `Digest`; `VmQemuStatusCurrent.FreeMemory`

### Changed (breaking)
- Api: `Storage.Create` no longer has `authsupported`
- Api: `Storage[storage].Update` no longer has `server` and requires `type`
- Api: `Cluster.Ha.Resources[sid].Migrate` requires `resource_type`
- Shared: `NodeCephMon.Service` is `bool?` instead of `int?`; `ClusterCephStatus` monitor `CrushLocation` is `object` instead of `string`

### Changed
- Api: `zone` of the SDN VNet IP methods and `cidr` of the firewall alias update are optional
- Extension: the health score of a running VM includes the guest disk when the guest reports it; a usage of 0 bytes (QEMU guest without agent) is ignored ([#131](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/131))

### Fixed
- Shared: the Ceph monitor list of Proxmox VE 9.3 could not be read: `service` is now `true` instead of `1`
- Shared: `ClusterCephStatus` could not be read with Ceph 20, which sends `crush_location` of the monitors as an array

## [9.2.6] - 2026-11-25

### Added
- Extension: High Availability helpers on `PveClient`: `GetHaResourceAsync` (by `sid` or by VM id, `null` when the resource does not exist), `CreateHaResourceAsync`, `EnsureHaResourceAsync` (creates or updates), `UpdateHaResourceAsync`, `DeleteHaResourceAsync` (with `purge` and `ignoreNotFound`); Proxmox VE 9 options `auto_rebalance` and `failback` ([#116](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/116))
- Extension: `DiskHelper` for VM and LXC disks: `GetFreeSlotAsync` (active and pending configuration, slot limits of each bus), `AttachDiskAsync`, `DetachDiskAsync`, `RemoveUnusedDiskAsync` ([#117](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/117))
- Extension: `VmHelper.DestroyVmAsync` stops a running guest, waits for it and checks the exit status of the stop and destroy tasks ([#126](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/126))
- Extension: `DiskHelper.GetOrphanedDisksAsync`, `RemoveOrphanedDiskAsync` and `PurgeOrphanedDisksAsync` (dry run by default) find and remove disk volumes whose VMID no longer exists in the cluster; base volumes of linked clones are kept ([#126](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/126))
- Api: `PveClientBase.GetTaskFromResult` is public ([#126](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/126))
- Extension: `VncWebSocketBridge(ILogger?)` constructor; `RemoteViewerHelper` passes `PveClient.LoggerFactory` ([#124](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/124))
- Documentation: titles of the pages carry the search terms, social card image; steps to a first result on the home page and in Getting started ([#113](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/113)) ([#114](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/114))

### Changed (breaking)
- Extension: `VmUnlockAsync` returns `Task<Result>` instead of `Task`: callers compile unchanged, recompile for the binary change ([#120](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/120))

### Changed
- Extension: the health score of a Node or running VM is the one of its worst resource (CPU, memory, Node root disk) instead of a weighted average, on the bands of the usage colors (70% warning, 80% danger); guest memory uses 85/95 because it includes the page cache; CPU never goes below 60. Storage uses the same bands. A Node with a full root disk now scores 0 instead of 80 ([#128](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/128))
- Api: email addresses are masked and new lines of parameter values escaped in the debug log ([#122](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/122))
- Tests: about 99% of the hand-written code covered, 897 tests ([#111](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/111)) ([#112](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/112))

### Fixed
- Api: a login answered without a ticket (proxy page, `{"data":null}`, empty body) threw `RuntimeBinderException` or `NullReferenceException`; `LoginAsync` and `LoginOpenIdAsync` return `false` ([#111](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/111))
- Api: the realm of `john@example.com@ldap` is what follows the last `@` ([#111](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/111))
- Api: a failed login after a successful one kept the old ticket and sent it with the next requests ([#111](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/111))
- Api: the log wrote in clear the ticket and CSRF token of the login, the value of a new API token (`Trace`) and the query string of GET and DELETE requests (`Debug`) ([#111](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/111))
- Api: `ToModel<T>()` threw `RuntimeBinderException` with a model that is not public; `ToEnumerable()` and `ToLogs()` threw when the answer had no `data` instead of returning an empty sequence ([#111](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/111))
- Api: `PveWebTermClient.DisconnectAsync` cancelled the connection before closing it, so the node never received the WebSocket close ([#112](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/112))
- Extension: `UploadFileToStorageAsync` did not send `checksum` and `checksumAlgorithm`, and refused the `import` content type ([#120](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/120))
- Extension: a Node `offline` or `unknown` and a storage `unknown` had a health score of 100; they give `null` ([#120](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/120))
- Extension: `VmHelper.CheckIdOrName` threw `NullReferenceException` on a guest without a name ([#120](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/120))
- Extension: `VncWebSocketBridge` left the viewer connected to a dead port when the session ended on the node or one direction failed, and swallowed every error; it now closes the viewer, refuses a second viewer and logs the direction that stopped ([#124](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/124))
- Extension: `VncWebSocketBridge` ran on the caller's context, so a busy UI thread stopped the relay without an error; it runs on the thread pool ([#125](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/125))

## [9.2.5] - 2026-10-03

### Added
- Documentation site: https://corsinvest.github.io/cv4pve-api-dotnet/, replaces the Markdown pages of `docs/`; every C# sample compiled against the library ([#107](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/107))
- CI: unit tests run on .NET 8, 9 and 10 for every pull request; the publish workflow can be run by hand for a tag ([#107](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/107))

### Changed (breaking)
- Api: `ResponseType.Response` removed: it called `/api2/response/`, which Proxmox VE does not have, so no call could work with it ([#109](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/109))
- Extension: `ApiExplorerHelper` removed, obsolete since 9.2.4: use `ApiRequest`, `ApiCommandLine` and `ApiSchema` of `Corsinvest.ProxmoxVE.Api.Extension.Shell` ([#109](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/109))

### Changed
- Api: when `PveClient.Timeout` expires the `Result` has status 408, as for the timeout of `HttpClient`; it was 500 ([#108](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/108))
- `PackageProjectUrl` points to the documentation site ([#107](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/107))

### Fixed
- Api: `WaitForTaskToFinishAsync(Result)` threw `RuntimeBinderException` when the call started no task: a call refused by Proxmox VE, a request that never reached the node, or a successful call without a task. It now returns `true`, nothing to wait for ([#108](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/108))
- Extension: `SnapshotHelper.CreateSnapshotAsync`, `RemoveSnapshotAsync` and `RollbackSnapshotAsync` return the refused `Result` instead of throwing ([#108](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/108))
- Api: `GetExitStatusTaskAsync` threw `RuntimeBinderException` for a task still running; it returns `null` ([#108](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/108))
- Extension: `ClientHelper` did not apply its timeout to the connection check: a host that does not answer was given up after the TCP timeout of the system (21 seconds on Windows) instead of 4 seconds, for each dead host of `--host` ([#108](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/108))

### Removed
- `Corsinvest.ProxmoxVE.Api.Test`, a console program used as a scratch pad, not part of any package ([#108](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/108))

## [9.2.4] - 2026-09-30

### Added
- Extension: new namespace `Corsinvest.ProxmoxVE.Api.Extension.Shell`, with API calls, aliases and the API schema as data and the formatting left to the caller ([#104](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/104))
  - `ApiRequest.ExecuteAsync` returns `ApiResponse` (status, error, rejected parameters, data, raw answer, task id); `--wait` support with `ApiWaitOptions` and exit status
  - `ApiCommandLine`: `--key value` parameters, alias expansion with placeholders, `--guest` lookup, `--yes` confirmation; a value placed in the path cannot change it
  - `ApiSchema`: methods, parameters, allowed values and children of a path (indexed values sorted as numbers); `ToTable` turns an answer into a table as `pvesh` shows it, with `ApiTableOptions` (`AllColumns`, `HumanReadable`)
  - `ApiSchemaText`: usage and `ls` text
  - `CancellationToken` on `ExecuteAsync`, `ExpandAliasAsync` and `GetChildrenAsync`
- Shared: SPICE helpers on `VmConfigQemu`: `IsSpiceDisplay`, `SpiceMonitors`, `HasSpiceAudio`, `HasSpiceUsb`, `HasSpiceFolderSharing`; they read `vga`, `audio0`, `usbN` and `spice_enhancements` as Proxmox VE does ([#99](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/99))
- Api: Ceph health mute (`HealthMute`, `HealthMuteIndex`) ([#102](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/102))

### Changed (breaking)
- Shared: `TableGenerator` is a table object: `TableGenerator.From(items).Column(key or expression).Title/Format/Align/When`, or `new TableGenerator(columns).AddRow(...)`. Numbers aligned right, Html and Markdown escaped, cells on more lines. The old static members are removed ([#104](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/104))
- Api: path parameters no longer repeated as method arguments: drop `route_map_id` from `GetRouteMapEntry`, `DeleteRouteMapEntry`, `UpdateRouteMapEntry`, `ListRouteMapEntriesForRouteMap` and `pci_id_or_mapping` from `PciIndex`, `Mdevscan`. The value comes from the indexer ([#102](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/102))
- Api: `asn`, `level`, `seq` are `long?` instead of `int?` (up to 4294967295): recompile ([#102](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/102))
- Metadata: the schema cache keeps every field of the schema (renderer, verbose description, formats, nested items, method name, links, path parameters) and has a format version; a cache of another version is not loaded ([#104](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/104))

### Changed
- Extension: `ApiExplorerHelper` is obsolete and runs on the Shell classes ([#104](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/104))
- Extension: schema values rendered again as `pvesh` does (sizes, percentages, durations, dates) ([#104](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/104))
- Api: `/cluster/ha/rules` `CreateRule` and `UpdateRule` have their parameters again (`rule`, `type`, `resources`, `affinity`, `nodes`, `strict`, `comment`, `disable`) ([#102](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/102))
- VM/CT selection logic moved to `VmHelper.GetVmsFromJollyAsync`, without API calls and covered by tests; `GetVmsAsync(client, jolly)` keeps its signature ([#100](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/100))
- `Directory.Packages.props` renamed to `Directory.Build.props`; Source Link, portable symbols (`.snupkg`), deterministic CI builds, code style enforced in build ([#98](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/98))
- Package tags fixed (`Api`, `Client`), Metadata product name fixed, `LICENSE` renamed to `LICENSE.md` and no longer packed (SPDX expression) ([#98](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/98))
- Package icon (Lucide `braces`), same style as the other cv4pve tools ([#98](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/98))
- CI: workflow permissions and job timeouts declared ([#97](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/97))

### Fixed
- Login with a second factor never worked on Proxmox VE 7+ (TOTP, WebAuthn, recovery keys): the answer to the challenge is now sent in a second call with `tfa-challenge`; a code without a type is sent as `totp:<code>`. `tfa-challenge` is masked in the debug log ([#103](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/103))
- `WaitForTaskToFinishAsync` returns true when the task is finished, also when the last check came after the timeout ([#103](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/103))
- `PveClientBase`: an answer that is not JSON gives a failed result instead of an exception ([#104](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/104))
- Shell: a 2xx answer without `data` is not a success ([#104](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/104))
- VM/CT selection: an excluded range (`-150:200`) no longer adds guests up to 200 ([#100](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/100))
- VM/CT selection: `@pool-` returns the guests of the cluster list, so exclusions and duplicates work with pools (`@all,-@pool-x`, `@pool-x,-100`) ([#100](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/100))
- VM/CT selection: `text%` matches names starting with the text and `%text` names ending with it; they were inverted ([#100](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/100))
- Metadata: parameters described with `allOf`/`oneOf` are read (POST/PUT `/cluster/ha/rules` lost them in every generator); a parameter required in only some variants becomes optional ([#101](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/101))
- The VNC WebSocket bridge accepted any certificate while sending the session cookie: it now follows `PveClient.ValidateCertificate` ([#99](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/99))
- SPICE: removed the proxy rewrite for `http://` proxies, which Proxmox VE rejects and which logged the whole `.vv` file, SPICE password included ([#99](https://github.com/Corsinvest/cv4pve-api-dotnet/pull/99))

## [9.2.3] and earlier

See [GitHub releases](https://github.com/Corsinvest/cv4pve-api-dotnet/releases).
