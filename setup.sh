#!/usr/bin/env bash
# Source this file so the non-secret choice lives in this shell only.
if [[ ${BASH_SOURCE[0]} == "$0" ]]; then
    echo "Use: source ./setup.sh [main|tester|developer] [provider model ...]" >&2
    exit 2
fi
workshop_select() {
    local slot=${1-main} app selection
    local name
    case "$slot" in
        main) name=WORKSHOP_MAIN; unset WORKSHOP_MODEL ;;
        tester) name=WORKSHOP_TESTER ;;
        developer) name=WORKSHOP_DEVELOPER ;;
        *) echo "Expected main, tester or developer." >&2; return 2 ;;
    esac
    if (( $# )); then shift; fi
    unset "$name"
    app="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)/modules/00-Preflight/bin/Debug/net10.0/Preflight.dll"
    [[ -f $app ]] || { echo "First run: dotnet build Workshop.slnx" >&2; return 2; }
    selection=$(dotnet "$app" setup "$slot" "$@") || return 2
    export "$name=${selection%$'\r'}"
}
workshop_select "$@"
