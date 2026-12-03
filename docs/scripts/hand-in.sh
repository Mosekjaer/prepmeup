#!/usr/bin/env bash
set -uo pipefail

DOCS="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
OUT="$DOCS/build/hand-in"
BUILD=1
[[ "${1:-}" == "--no-build" ]] && BUILD=0

failed=()
index=()

if [[ $BUILD == 1 && ! -f "$DOCS/latexmkrc" ]]; then
  echo "docs/latexmkrc is missing. Copy docs/latexmkrc.example to docs/latexmkrc first." >&2
  exit 1
fi

if ! command -v drawio >/dev/null; then
  for exe in "/c/Program Files/draw.io/draw.io.exe" "/Applications/draw.io.app/Contents/MacOS/draw.io"; do
    if [[ -x "$exe" ]]; then
      mkdir -p "$DOCS/build/.bin"
      printf '#!/usr/bin/env bash\nexec "%s" "$@"\n' "$exe" > "$DOCS/build/.bin/drawio"
      chmod +x "$DOCS/build/.bin/drawio"
      export PATH="$DOCS/build/.bin:$PATH"
      break
    fi
  done
fi

rm -rf "$OUT"
mkdir -p "$OUT/appendices"

if [[ $BUILD == 1 ]]; then
  echo "==> report"
  (cd "$DOCS" && { latexmk -silent main.tex || latexmk -g -silent main.tex; } >/dev/null) \
    || failed+=("report")
fi
if [[ -f "$DOCS/build/main.pdf" ]]; then
  cp "$DOCS/build/main.pdf" "$OUT/PrepMeUp-report.pdf"
  index+=("Report|PrepMeUp-report.pdf")
else
  failed+=("report (no PDF)")
fi

while IFS= read -r tex; do
  grep -q '\\documentclass' "$tex" || continue

  dir="$(dirname "$tex")"
  group="$(basename "$dir")"
  category="$(basename "$(dirname "$dir")")"
  base="$(basename "$tex" .tex)"

  name="$base"
  num="$((10#${group%%-*}))"
  while [[ "$name" =~ ^([0-9]+)-(.*)$ ]]; do
    num="$num.$((10#${BASH_REMATCH[1]}))"
    name="${BASH_REMATCH[2]}"
  done

  [[ "$name" == *template* ]] && continue

  if [[ $BUILD == 1 ]]; then
    echo "==> $num $name"
    lmk=(-r ../../../latexmkrc -pdf -outdir=build -silent "$base.tex")
    (cd "$dir" && { latexmk "${lmk[@]}" || latexmk -g "${lmk[@]}"; } >/dev/null) \
      || failed+=("$num $name")
  fi

  pdf="$dir/build/$base.pdf"
  if [[ ! -f "$pdf" ]]; then
    failed+=("$num $name (no PDF)")
    continue
  fi

  target="appendices/$category/$group/$num-$name.pdf"
  mkdir -p "$OUT/$(dirname "$target")"
  cp "$pdf" "$OUT/$target"
  index+=("$num|$target")
done < <(find "$DOCS/appendices" -name '*.tex' -not -path '*/build/*' | sort)

form="$DOCS/appendices/process/08-team/03-ai-declaration-au-form.pdf"
form_target="appendices/process/08-team/8.3-ai-declaration.pdf"
if [[ -f "$form" ]]; then
  mkdir -p "$OUT/$(dirname "$form_target")"
  cp "$form" "$OUT/$form_target"
  index+=("8.3|$form_target")
else
  failed+=("8.3 ai-declaration (export 03-ai-declaration-au-form.docx to PDF)")
fi

ROOT="$(git -C "$DOCS" rev-parse --show-toplevel)"
source_zip="PrepMeUp-source.zip"
source_excludes=(
  ':(exclude)context'
  ':(exclude)context*'
  ':(exclude).claude'
  ':(exclude).agents'
  ':(exclude).mcp.json'
  ':(exclude)tasks'
  ':(exclude,glob)**/AGENTS.md'
  ':(exclude,glob)**/CLAUDE.md'
)
if ! git -C "$ROOT" diff --quiet HEAD -- . "${source_excludes[@]}"; then
  echo "Warning: uncommitted changes are not in $source_zip, it is built from HEAD." >&2
fi
if git -C "$ROOT" archive --format=zip --prefix=PrepMeUp-source/ -o "$OUT/$source_zip" HEAD -- . "${source_excludes[@]}"; then
  index+=("Source|$source_zip")
else
  failed+=("source zip")
fi

{
  echo "PrepMeUp - hand-in, SW4PRJ4 group 3"
  echo "Built $(date '+%Y-%m-%d %H:%M') from commit $(git -C "$DOCS" rev-parse --short HEAD 2>/dev/null || echo unknown)"
  echo
  for row in "${index[@]}"; do
    printf '%-8s %s\n' "${row%%|*}" "${row#*|}"
  done
} > "$OUT/INDEX.txt"

if command -v zip >/dev/null; then
  (cd "$DOCS/build" && rm -f PrepMeUp-hand-in.zip && zip -qr PrepMeUp-hand-in.zip hand-in)
  echo "Zip: docs/build/PrepMeUp-hand-in.zip"
fi

echo
echo "Hand-in: docs/build/hand-in (${#index[@]} files)"
if (( ${#failed[@]} )); then
  echo "Failed:" >&2
  printf '  %s\n' "${failed[@]}" >&2
  exit 1
fi
