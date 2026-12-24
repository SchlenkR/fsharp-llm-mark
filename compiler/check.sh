# Usage: check.sh <template> <input> [build|link]
# Exit 10 solution/contract, 11 tests do not link, 12 tests fail, 13 allowed probe rejected, 14 violation accepted, 15 new case not reported.
set -eu
template=$1
input=$2
until=${3:-run}
work=$(mktemp -d)
cp -R "$template"/. "$work"
cd "$work"
cp "$input/Solution.fs" "$input/Contract.fs" .
if [ -f "$input/Given.fs" ]; then
    cp "$input/Given.fs" .
    sed 's|<Compile Include="Solution.fs" />|<Compile Include="Given.fs" /><Compile Include="Solution.fs" />|' Solution.fsproj > given.tmp
    mv given.tmp Solution.fsproj
fi
dotnet build Solution.fsproj --no-restore --nologo -v:q || exit 10
echo BENCH_BUILT
if [ $until = build ]; then exit 0; fi
cp "$input/Checks.fs" checks/
dotnet build checks/Checks.fsproj --no-restore --no-dependencies --nologo -v:q || exit 11
echo BENCH_LINKED
if [ $until = link ]; then exit 0; fi
dotnet checks/bin/Debug/net10.0/Checks.dll || exit 12

if [ -d "$input/probes" ]; then
    includes=''
    for file in "$input"/probes/*.fs; do
        cp "$file" checks/
        includes="$includes<Compile Include=\"$(basename "$file")\" />"
    done
    sed "s|<Compile Include=\"Checks.fs\" />|$includes|; s|<OutputType>Exe</OutputType>|<OutputType>Library</OutputType>|" checks/Checks.fsproj > checks/probes.tmp
    mv checks/probes.tmp checks/Checks.fsproj
    dotnet build checks/Checks.fsproj --no-restore --no-dependencies --nologo -v:q || exit 13
    echo BENCH_PROBES_BUILT
    dotnet build checks/Checks.fsproj --no-restore --no-dependencies --nologo -v:q -p:DefineConstants=VIOLATION > violations.log && exit 14
    for file in "$input"/probes/*.fs; do
        name=$(basename "$file")
        codes=$(grep -E "[/(]?$name\([0-9]+,[0-9]+\): error" violations.log | grep -oE 'error FS[0-9]+' | sort -u | tr '\n' ' ' || true)
        echo "PROBE $name ${codes:-accepted}"
        # Only type errors count. A missing name or a syntax error would reject the probe for the wrong reason.
        case "$codes" in
            '') exit 14 ;;
            *) for code in $(echo "$codes" | grep -oE 'FS[0-9]+'); do
                   case $code in FS0001|FS0041|FS0043|FS0193) ;; *) exit 14 ;; esac
               done ;;
        esac
    done
    echo BENCH_PROBES_REJECTED
fi

# Each extra case is added in a build of its own because the compiler names only one missing case per match.
if [ -d "$input/extended" ]; then
    for file in "$input"/extended/*.fs; do
        name=$(basename "$file" .fs)
        cp "$file" Given.fs
        dotnet build Solution.fsproj --no-restore --nologo -v:q > extended.log || { cat extended.log; exit 15; }
        if ! grep -E 'Solution\.fs\([0-9]+,[0-9]+\): warning FS0025' extended.log | grep -q "$name"; then
            echo "EXTENDED $name silent"
            exit 15
        fi
        echo "EXTENDED $name reported"
    done
fi
