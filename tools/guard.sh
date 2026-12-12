#!/bin/sh
# The agent's guard (ADR-521): builds the core and its tests (banned APIs, analysers, nullable: all errors) and runs the rule tests
# (the classes with the trait Category=Guard: the tiers, the size ratchet, the source scans), so a broken project rule is met while the
# work is done and not at the end.
#
#   sh tools/guard.sh             run it now
#   (as a Claude Code hook)       the hook's JSON on stdin; runs only after an edit to a source or build file
#
# Exit 0: the rules hold, or the edit was to another kind of file. Exit 2: a rule is broken, the build is, or it could not be
# checked; what and where on stderr.
# One run at a time: an edit made while a run is going asks that run to go once more and returns at once.
# It sees edits made with the Edit and Write tools; a file changed from a shell is checked by the next such edit or by running it by hand.
# An edit inside a subagent's worktree (.claude/worktrees/) is not checked by the hook: run it by hand there.

root=$(cd "$(dirname "$0")/.." && pwd)

# As a hook: only a source or build file is worth a run, and the tree checked is the edited file's (an agent's worktree has its own).
if [ ! -t 0 ]; then
    edited=$(sed -n 's/.*"file_path"[[:space:]]*:[[:space:]]*"\([^"]*\)".*/\1/p' | head -n 1)
    case "$edited" in
        '') ;;
        *.cs | *.csproj | *.props | *.targets | *.editorconfig | *.globalconfig | *CodeMetricsConfig.txt | *BannedSymbols.*.txt)
            folder=$(dirname "$(printf '%s' "$edited" | sed 's/\\\\/\//g; s/\\/\//g')")
            while [ -n "$folder" ] && [ "$folder" != "/" ] && [ "$folder" != "." ] && [ "${folder%:}" = "$folder" ]; do
                if [ -f "$folder/EternalWars.sln" ]; then root=$(cd "$folder" && pwd); break; fi
                folder=$(dirname "$folder")
            done
            # A subagent's worktree: the hook's report would go to the session that started the agent, not to the agent, so the agent
            # runs the guard by hand in its tree before it finishes.
            case "$root" in */.claude/worktrees/*) exit 0 ;; esac
            ;;
        *) exit 0 ;;
    esac
fi

project="$root/tests/EternalWars.Core.Tests/EternalWars.Core.Tests.csproj"
tests="$root/tests/EternalWars.Core.Tests/bin/Debug/net10.0/EternalWars.Core.Tests.dll"
state="$root/tests/EternalWars.Core.Tests/obj"
lock="$state/guard.lock"
again="$state/guard.again"
log="$state/guard.log"

# Not restored yet (a new clone): a hook never restores.
[ -f "$state/project.assets.json" ] || { echo "guard: run 'dotnet build EternalWars.sln' once first" >&2; exit 0; }

held=
trap '[ -n "$held" ] && rm -rf "$lock"' EXIT
trap 'exit 2' INT TERM

# The lock is a folder (made in one step) holding when its run began; one left by a killed run is taken over once it is older than
# the hook's own time limit (ten minutes).
acquire() {
    if [ -d "$lock" ]; then
        began=$(cat "$lock/began" 2>/dev/null || echo 0)
        [ $(($(date +%s) - began)) -gt 660 ] && rm -rf "$lock"
    fi
    mkdir "$lock" 2>/dev/null || return 1
    held=1
    date +%s > "$lock/began"
}

release() {
    rm -rf "$lock"
    held=
}

build() {
    dotnet build "$project" --no-restore -nologo -v q -clp:NoSummary > "$log" 2>&1
}

# Only a file held by another build or a running app (a copy or a write that failed) is "not checked"; every other failure is the
# build's, a broken project file or a crashed analyser as much as a compile error.
held_files='error (MSB3021|MSB3026|MSB3027|CS2012)'
only_held_files() {
    grep -qE "$held_files" "$log" && ! grep -E 'error [A-Za-z]+[0-9]+' "$log" | grep -qvE "$held_files"
}

check() {
    built=1
    if ! build; then
        built=0
        tries=0
        while [ "$built" -eq 0 ] && [ "$tries" -lt 6 ] && only_held_files; do
            sleep 10 # another build has the files: again when it is done, for a minute
            tries=$((tries + 1))
            build && built=1
        done
    fi

    if [ "$built" -eq 0 ]; then
        if only_held_files; then
            echo "guard: another build or a running app held the files for a minute; not checked, run 'sh tools/guard.sh' when it is done" >&2
            return 2
        fi

        echo "guard: the build is broken" >&2
        if grep -qE 'error [A-Za-z]+[0-9]+' "$log"; then
            grep -E 'error [A-Za-z]+[0-9]+' "$log" | sed 's/ \[[^]]*\]$//' | sort -u | head -n 12 >&2
        else
            tail -n 30 "$log" >&2
        fi
        return 2
    fi

    if ! dotnet "$tests" -trait "Category=Guard" > "$log" 2>&1; then
        echo "guard: a project rule is broken (a test with the trait Category=Guard)" >&2
        grep -vE '^\s*$|^xUnit\.net|^  Discover|^  Start|^  Finish' "$log" | head -n 24 >&2
        return 2
    fi

    if ! grep -qE 'Total: [1-9]' "$log"; then
        echo "guard: no test carries the trait Category=Guard, so nothing was checked" >&2
        return 2
    fi

    return 0
}

while :; do
    if ! acquire; then : > "$again"; exit 0; fi
    while :; do
        rm -f "$again"
        check
        result=$?
        [ "$result" -eq 0 ] || exit 2
        [ -e "$again" ] || break
    done
    release
    [ -e "$again" ] || break # an edit that came as the run ended
done
exit 0
