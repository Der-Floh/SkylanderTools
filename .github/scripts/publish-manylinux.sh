#!/usr/bin/env bash
# Publishes a project ahead of time inside the manylinux_2_28 container of this machine's architecture, with the machine's own
# .NET SDK and NuGet cache, so that it runs on glibc 2.28; then checks that the app itself needs nothing newer.
# Usage: .github/scripts/publish-manylinux.sh <project> <version> <publish-dir>
set -euo pipefail

max_glibc="2.28"
architecture="$(uname -m)"
case "$architecture" in
    x86_64) runtime="linux-x64" ;;
    aarch64) runtime="linux-arm64" ;;
    *) echo "There is no release for $architecture." >&2; exit 1 ;;
esac
image="${MANYLINUX_IMAGE:-quay.io/pypa/manylinux_2_28_$architecture}"

project="$1"
version="$2"
publish_dir="$3"

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
dotnet_root="${DOTNET_ROOT:-$(dirname "$(readlink -f "$(command -v dotnet)")")}"
nuget_cache="${NUGET_PACKAGES:-$HOME/.nuget/packages}"
mkdir -p "$publish_dir" "$nuget_cache"
publish_dir="$(cd "$publish_dir" && pwd)"

docker run --rm \
    --volume "$repo_root:/src" --volume "$publish_dir:/out" --volume "$dotnet_root:/opt/dotnet:ro" --volume "$nuget_cache:/nuget" \
    --workdir /src \
    --env NUGET_PACKAGES=/nuget --env DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1 --env DOTNET_NOLOGO=1 --env DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    --env HOST_OWNER="$(id -u):$(id -g)" \
    "$image" bash -euo pipefail -c '
        dnf install --assumeyes --quiet --disablerepo=epel clang zlib-devel
        status=0
        /opt/dotnet/dotnet publish "$0" -r "$1" -p:PublishProfile=release -p:Version="$2" -p:PublishDir=/out/ -clp:ForceConsoleColor || status=$?
        chown -R "$HOST_OWNER" /src /out /nuget
        exit $status
    ' "$project" "$runtime" "$version"

# Libraries of others may need more. The app has to do without those where they can't be loaded.
too_new=0
while IFS= read -r -d '' file; do
    head -c 4 "$file" | grep -q $'\x7fELF' || continue
    required="$(objdump -T "$file" | grep -o 'GLIBC_[0-9][0-9.]*' | sed 's/^GLIBC_//' | sort -V | tail -n 1)"
    echo "$(basename "$file") needs glibc ${required:-of any version}."
    if [[ -x "$file" && "$file" != *.so* && "$(printf '%s\n' "$required" "$max_glibc" | sort -V | tail -n 1)" != "$max_glibc" ]]; then
        echo "The releases have to run on glibc $max_glibc." >&2
        too_new=1
    fi
done < <(find "$publish_dir" -maxdepth 1 -type f -print0)

exit $too_new
