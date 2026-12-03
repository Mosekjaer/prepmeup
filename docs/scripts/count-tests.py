import csv
import json
import os
import subprocess
import sys
import tempfile

DOCS = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ROOT = os.path.dirname(DOCS)
OUTPUT = os.path.join(DOCS, "assets", "data", "test-counts.csv")

CLIENT_AREAS = {
    "mobile": {
        "login": ["auth.test.tsx"],
        "home": ["home.test.tsx", "subscription-summary.test.tsx"],
        "build-order": ["build-order.test.tsx", "confirm-order.test.tsx", "package-type.test.tsx"],
        "orders": ["orders.test.tsx"],
        "onboarding": ["onboarding.test.tsx", "profile.test.tsx"],
        "navigation": ["tabs-layout.test.tsx"],
        "api": ["api-config.test.ts", "api.test.ts"],
    },
    "admin": {
        "login-gate": ["auth-gate.test.tsx"],
        "dispatch-queue": ["dispatch-queue.test.tsx"],
        "marking": ["use-mark-order-shipped.test.ts"],
        "loading": ["use-planned-orders.test.ts"],
        "router": ["router.test.tsx", "app-layout.test.tsx"],
        "config": ["config.test.ts"],
    },
}


def run(command, cwd):
    result = subprocess.run(command, cwd=cwd, capture_output=True, text=True, shell=os.name == "nt")
    if result.returncode != 0:
        sys.exit(f"{' '.join(command)} failed in {cwd}:\n{result.stderr}")
    return result.stdout


def count_dotnet(project):
    output = run(["dotnet", "test", f"tests/{project}", "--list-tests"], ROOT)
    lines = output.splitlines()
    start = next(i for i, line in enumerate(lines) if "The following Tests are available" in line)
    return sum(1 for line in lines[start + 1:] if line.startswith(" ") and line.strip())


def count_vitest(app, areas):
    with tempfile.TemporaryDirectory() as folder:
        report = os.path.join(folder, "vitest.json")
        run(["npx", "vitest", "run", "--reporter=json", f"--outputFile={report}"], os.path.join(ROOT, "clients", "apps", app))
        with open(report, encoding="utf-8") as handle:
            results = json.load(handle)["testResults"]
    per_file = {}
    for result in results:
        name = os.path.basename(result["name"].replace("\\", "/"))
        per_file[name] = per_file.get(name, 0) + len(result["assertionResults"])
    tests = sum(per_file.values())
    mapped = {name for files in areas.values() for name in files}
    unmapped = sorted(set(per_file) - mapped)
    if unmapped:
        sys.exit(f"Test files in {app} without an area in count-tests.py: {', '.join(unmapped)}")
    rows = [(f"{app}-{area}", sum(per_file.get(name, 0) for name in files)) for area, files in areas.items()]
    return tests, rows


def main():
    rows = [("unit", count_dotnet("PrepMeUp.Tests.Unit")), ("integration", count_dotnet("PrepMeUp.Tests.Integration"))]
    client_total = 0
    for app, areas in CLIENT_AREAS.items():
        total, area_rows = count_vitest(app, areas)
        client_total += total
        rows.append((app, total))
        rows.extend(area_rows)
    rows.append(("client", client_total))
    with open(OUTPUT, "w", newline="", encoding="utf-8") as handle:
        writer = csv.writer(handle, lineterminator="\n")
        writer.writerow(["key", "value"])
        writer.writerows(rows)
    for key, value in rows:
        print(f"{key:28s} {value:5d}")
    print(f"Written to {os.path.relpath(OUTPUT, ROOT)}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
