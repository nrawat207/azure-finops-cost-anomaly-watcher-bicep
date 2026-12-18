#!/usr/bin/env bash
# Runs a what-if (default) or a create deployment of infra/main.bicep for one environment.
#
# Usage:
#   scripts/deploy-local.sh -e dev -g rg-finops-dev -l eastus2          # what-if only
#   scripts/deploy-local.sh -e dev -g rg-finops-dev -l eastus2 --deploy # what-if, then create
set -euo pipefail

usage() {
  echo "Usage: $0 -e <dev|uat|prod> -g <resource-group> -l <location> [--deploy]" >&2
  exit 1
}

environment=""
resource_group=""
location=""
deploy=false

while [[ $# -gt 0 ]]; do
  case "$1" in
    -e) environment="$2"; shift 2 ;;
    -g) resource_group="$2"; shift 2 ;;
    -l) location="$2"; shift 2 ;;
    --deploy) deploy=true; shift ;;
    *) usage ;;
  esac
done

[[ -n "$environment" && -n "$resource_group" && -n "$location" ]] || usage
case "$environment" in
  dev|uat|prod) ;;
  *) usage ;;
esac

root="$(cd "$(dirname "$0")/.." && pwd)"
template="$root/infra/main.bicep"
parameters="$root/infra/parameters/$environment.bicepparam"

az account show --output none || { echo "Not logged in. Run az login first." >&2; exit 1; }

az group create --name "$resource_group" --location "$location" --output none

az deployment group what-if \
  --resource-group "$resource_group" \
  --template-file "$template" \
  --parameters "$parameters" \
  --result-format ResourceIdOnly

if [[ "$deploy" != true ]]; then
  echo "What-if complete. Re-run with --deploy to create the resources."
  exit 0
fi

az deployment group create \
  --name "finops-$environment-$(date -u +%Y%m%d%H%M%S)" \
  --resource-group "$resource_group" \
  --template-file "$template" \
  --parameters "$parameters" \
  --output table
