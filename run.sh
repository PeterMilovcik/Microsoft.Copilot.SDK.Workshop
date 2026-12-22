#!/usr/bin/env bash
set -euo pipefail
cd -- "$(dirname -- "${BASH_SOURCE[0]}")"
if [[ ! ${1-} =~ ^(0?[0-9]|10)$ || $# -gt 2 || ( $# == 2 && ! $2 =~ ^--(live|scripted|probe|check-tester|check-developer|hybrid|hybrid-scripted)$ ) ]]; then
    echo "Usage: bash run.sh 00-10 [--live | --scripted], 00 [--probe | --check-tester | --check-developer], 07 [--hybrid | --hybrid-scripted]" >&2
    exit 2
fi
printf -v prefix '%02d' "$((10#$1))"
shift
shopt -s nullglob
projects=(modules/"$prefix"-*/*.csproj)
if [[ ${#projects[@]} != 1 ]]; then
    echo "Expected one project for $prefix" >&2
    exit 2
fi
case "${1-}" in
    --live|--hybrid|--check-tester|--check-developer)
        file=${projects[0]##*/}
        app="${projects[0]%/*}/bin/Debug/net10.0/${file%.csproj}.dll"
        [[ -f $app ]] || { echo 'First run: dotnet build Workshop.slnx' >&2; exit 2; }
        exec dotnet "$app" "$@" ;;
    *) exec dotnet run --project "${projects[0]}" -- "$@" ;;
esac
