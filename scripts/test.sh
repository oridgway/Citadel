#!/usr/bin/env bash
set -euo pipefail

usage()
{
    cat <<'USAGE'
Usage: scripts/test.sh [quick|standard|full] [-c|--configuration Debug|Release]
  quick     Ordinary tests only (default).
  standard  Complete suite in one configuration.
  full      Complete suite in Debug and Release; no configuration override.
Quick and Standard default to Debug. Use -h or --help for this usage.
Override test workers with CITADEL_TEST_WORKERS=<positive integer>.
USAGE
}

invalid_argument()
{
    printf 'error: %s\n' "$1" >&2
    usage >&2
    exit 2
}

profile=quick
configuration=Debug
profile_supplied=false
configuration_supplied=false
while (($# > 0)); do
    case "$1" in
        quick|standard|full)
            if [[ "$profile_supplied" == true ]]; then
                invalid_argument 'Specify only one profile.'
            fi
            profile="$1"
            profile_supplied=true
            shift
            ;;
        -c|--configuration)
            if [[ "$configuration_supplied" == true ]]; then
                invalid_argument 'Specify the configuration only once.'
            fi
            if (($# < 2)); then
                invalid_argument 'A configuration value is required.'
            fi
            case "$2" in
                Debug|Release) configuration="$2" ;;
                *) invalid_argument "Unknown configuration: $2" ;;
            esac
            configuration_supplied=true
            shift 2
            ;;
        -h|--help)
            if (($# != 1)) || [[ "$profile_supplied" == true || "$configuration_supplied" == true ]]; then
                invalid_argument 'Use --help on its own.'
            fi
            usage
            exit 0
            ;;
        *) invalid_argument "Unknown argument: $1" ;;
    esac
done

if [[ "$profile" == full && "$configuration_supplied" == true ]]; then
    invalid_argument 'Full always uses both Debug and Release; omit the configuration.'
fi

worker_override="${CITADEL_TEST_WORKERS:-}"
if [[ -n "$worker_override" ]]; then
    if [[ ! "$worker_override" =~ ^[1-9][0-9]*$ || ${#worker_override} -gt 10 ]]; then
        invalid_argument 'CITADEL_TEST_WORKERS must be a positive integer.'
    fi
    if ((worker_override > 2147483647)); then
        invalid_argument 'CITADEL_TEST_WORKERS exceeds the supported integer range.'
    fi
fi

repository_root="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
cd -- "$repository_root"

run_configuration()
{
    local runner_configuration="$1"
    local -a test_arguments=(test Citadel.slnx -m:1 --no-build --configuration "$runner_configuration")
    if [[ "$profile" == quick ]]; then
        test_arguments+=(--filter 'Category!=Native&Category!=CortexM7')
    fi

    if [[ -n "$worker_override" ]]; then
        test_arguments+=(-- "xUnit.MaxParallelThreads=$worker_override")
    fi

    printf 'Running %s verification (%s).\n' "$profile" "$runner_configuration"
    dotnet build Citadel.slnx -m:1 --configuration "$runner_configuration"
    dotnet "${test_arguments[@]}"
}

if [[ "$profile" == full ]]; then
    run_configuration Debug
    run_configuration Release
else
    run_configuration "$configuration"
fi
