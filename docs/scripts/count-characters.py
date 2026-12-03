import csv
import glob
import os
import re
import subprocess
import sys
import tempfile

LIMIT = 72000
SKIPPED_ENVIRONMENTS = ["table", "figure", "code", "tikzpicture", "minted", "verbatim", "tabular"]


def strip_non_counted(source):
    text = re.sub(r"(?<!\\)%.*", "", source)
    for env in SKIPPED_ENVIRONMENTS:
        text = re.sub(r"\\begin\{%s\}.*?\\end\{%s\}" % (env, env), " ", text, flags=re.S)
    text = re.sub(r"\\drawiofig(\[[^\]]*\])?\{[^}]*\}\{(?:[^{}]|\{[^{}]*\})*\}\{[^}]*\}", " ", text)
    text = re.sub(r"\\beforehandin\{(?:[^{}]|\{[^{}]*\})*\}", " ", text)
    text = re.sub(r"\\pgfplotstableread.*", " ", text)
    text = re.sub(r"\\newcommand.*", " ", text)
    return text


def texcount(path, *flags):
    result = subprocess.run(["texcount", *flags, "-1", "-sum", path], capture_output=True, text=True, check=True)
    return int(result.stdout.split()[-1])


def count_file(path, workdir):
    with open(path, encoding="utf-8") as handle:
        text = strip_non_counted(handle.read())
    stripped = os.path.join(workdir, "stripped.tex")
    with open(stripped, "w", encoding="utf-8") as handle:
        handle.write(text)
    letters = texcount(stripped, "-char")
    words = texcount(stripped)
    plain = re.sub(r"\\(cite|autoref|ref|label|pageref)(\[[^\]]*\])?\{[^}]*\}", "X", text)
    plain = re.sub(r"\\[a-zA-Z]+\*?", "", plain)
    punctuation = len(re.findall(r"[.,;:()?!'\"]", plain))
    return letters + words + punctuation


def main():
    docs = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    chapters = sorted(glob.glob(os.path.join(docs, "report", "chapters", "0[1-9]-*.tex")))
    total = 0
    with tempfile.TemporaryDirectory() as workdir:
        for path in chapters:
            count = count_file(path, workdir)
            total += count
            print(f"{os.path.relpath(path, docs):45s} {count:7d}")
    print(f"{'Total':45s} {total:7d} / {LIMIT} ({LIMIT - total} left)")
    if "--write" in sys.argv:
        output = os.path.join(docs, "assets", "data", "character-count.csv")
        with open(output, "w", newline="", encoding="utf-8") as handle:
            writer = csv.writer(handle, lineterminator="\n")
            writer.writerow(["key", "value"])
            writer.writerow(["characters", total])
    return 0 if total <= LIMIT else 1


if __name__ == "__main__":
    sys.exit(main())
