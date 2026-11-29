#!/usr/bin/env python3
import csv
from collections import Counter
from datetime import date
from pathlib import Path

DATA = Path(__file__).parent
OUT = DATA.parent.parent / "appendices" / "process" / "07-method"
SPRINTS = [
    (1, date(2026, 9, 16), date(2026, 9, 29)),
    (2, date(2026, 9, 30), date(2026, 10, 6)),
    (3, date(2026, 10, 7), date(2026, 10, 27)),
    (4, date(2026, 10, 28), date(2026, 11, 3)),
    (5, date(2026, 11, 4), date(2026, 11, 17)),
    (6, date(2026, 11, 18), date(2026, 12, 1)),
    (7, date(2026, 12, 2), date(2026, 12, 11)),
]
STATUS = {"done": "Done", "archived": "Archived", "to-do": "To Do",
          "in-progress": "In Progress", "in-review": "In Review", "planned": "Backlog"}
ESCAPES = {"\\": r"\textbackslash{}", "&": r"\&", "%": r"\%", "$": r"\$", "#": r"\#", "_": r"\_",
           "{": r"\{", "}": r"\}", "~": r"\textasciitilde{}", "^": r"\textasciicircum{}",
           "½": r"\textonehalf{}", "–": "--", "…": "..."}


def tex(text):
    return "".join(ESCAPES.get(ch, ch) for ch in text)


def sprint_of(day):
    for number, first, last in SPRINTS:
        if first <= day <= last:
            return number
    return None


def read(name):
    with open(DATA / name, newline="", encoding="utf-8") as handle:
        return list(csv.DictReader(handle))


def day_month(iso):
    year, month, day = iso.split("-")
    return f"{day}-{month}-{year}"


cards = read("kaneo-cards.csv")
lines = []
for card in cards:
    sprints = ", ".join(card["sprints"].split()) or "--"
    lines.append(" & ".join([
        card["number"], tex(card["title"]), tex(card["points"]) or "--", sprints,
        tex(card["owner"]) or "--", STATUS.get(card["status"], card["status"]),
    ]) + r" \\")
(OUT / "logbook-cards.tex").write_text("\n".join(lines) + "\n", encoding="utf-8")

pulls = read("merged-pull-requests.csv")
lines = [f"{p['number']} & {day_month(p['merged'])} & {tex(p['title'])} \\\\" for p in pulls]
(OUT / "logbook-pull-requests.tex").write_text("\n".join(lines) + "\n", encoding="utf-8")

per_sprint = Counter(sprint_of(date.fromisoformat(p["merged"])) for p in pulls)
lines = [f"{number} & {first.day}/{first.month} -- {last.day}/{last.month} & {per_sprint.get(number, 0)} \\\\"
         for number, first, last in SPRINTS]
(OUT / "logbook-merges-per-sprint.tex").write_text("\n".join(lines) + "\n", encoding="utf-8")
print(len(cards), "cards,", len(pulls), "pull requests,", dict(sorted((k or 0, v) for k, v in per_sprint.items())))
