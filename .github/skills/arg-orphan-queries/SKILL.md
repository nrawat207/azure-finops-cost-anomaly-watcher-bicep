---
name: arg-orphan-queries
description: Azure Resource Graph KQL patterns to find orphaned disks, public IPs, NICs and stopped-not-deallocated VMs. Use when writing or modifying detectors or .kql files.
---
# ARG orphan queries

Rules: always `project` the columns below; always exclude `finops-exempt` tagged resources; use `=~` for case-insensitive type matches;
ARG is eventually consistent (minutes) — never delete automatically.

## orphaned-disks.kql
```kql
resources
| where type =~ 'microsoft.compute/disks'
| where isempty(managedBy)
| where tostring(properties.diskState) =~ 'Unattached'
| where name !endswith '-ASRReplica' and name !startswith 'ms-asr-' and name !startswith 'asrseeddisk-'
| where isempty(tostring(tags['finops-exempt']))
| extend skuName = tostring(sku.name), tier = tostring(sku.tier),
         sizeGb = toint(properties.diskSizeGB),
         created = todatetime(properties.timeCreated),
         ageDays = datetime_diff('day', now(), todatetime(properties.timeCreated))
| project id, name, resourceGroup, subscriptionId, location, skuName, tier, sizeGb, created, ageDays, tags
```
## orphaned-public-ips.kql
```kql
resources
| where type =~ 'microsoft.network/publicipaddresses'
| where isnull(properties.ipConfiguration) and isnull(properties.natGateway)
| where isempty(tostring(tags['finops-exempt']))
| extend skuName = tostring(sku.name), allocation = tostring(properties.publicIPAllocationMethod)
| project id, name, resourceGroup, subscriptionId, location, skuName, allocation, tags
```
## orphaned-nics.kql
```kql
resources
| where type =~ 'microsoft.network/networkinterfaces'
| where isnull(properties.virtualMachine) and isnull(properties.privateEndpoint)
| where isempty(tostring(tags['finops-exempt']))
| project id, name, resourceGroup, subscriptionId, location, tags
```
## stopped-not-deallocated-vms.kql  (still billing compute)
```kql
resources
| where type =~ 'microsoft.compute/virtualmachines'
| extend power = tostring(properties.extended.instanceView.powerState.code),
         vmSize = tostring(properties.hardwareProfile.vmSize)
| where power =~ 'PowerState/stopped'
| where isempty(tostring(tags['finops-exempt']))
| project id, name, resourceGroup, subscriptionId, location, vmSize, tags
```
## running-vms.kql
```kql
resources
| where type =~ 'microsoft.compute/virtualmachines'
| extend power = tostring(properties.extended.instanceView.powerState.code),
         vmSize = tostring(properties.hardwareProfile.vmSize),
         osType = tostring(properties.storageProfile.osDisk.osType)
| where power =~ 'PowerState/running'
| where isempty(tostring(tags['finops-exempt']))
| project id, name, resourceGroup, subscriptionId, location, vmSize, osType, tags
```
## Client notes
- Paging: pass `Options.SkipToken`; loop until `SkipToken` null. Max 1000 subscriptions per request.
- Required RBAC: **Reader** on each subscription (ARG returns only readable resources).
- Mention in docs: VMSS-managed and AKS-managed disks have `managedBy` set — they are not flagged.
