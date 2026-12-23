#!/bin/bash
# 编译并运行测试：./run.sh cast | wall | pano | 种子数 | perf
cd "$(dirname "$0")"; ~/.dotnet/dotnet build -c Release 2>&1 | grep -E "error|warn" | sort -u | sed 's/\[.*//' | head -30
[ ${PIPESTATUS[1]} -eq 0 ] && grep -q . /dev/null; if ~/.dotnet/dotnet build -c Release --no-restore 2>&1 | grep -q "error"; then exit 1; fi
~/.dotnet/dotnet bin/Release/net8.0/sim.dll "$@"
