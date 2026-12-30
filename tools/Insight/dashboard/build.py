"""Writes the dashboard's documents as JSON files: python3 build.py OUT_FOLDER PROJECT_ID"""
import json, pathlib, sys
out = pathlib.Path(sys.argv[1]); out.mkdir(parents=True, exist_ok=True); project = sys.argv[2]; here = pathlib.Path(__file__).parent
Q = {
 "headline": ("The last 7 days", "Players, matches and time, against the 7 days before.", "select *, players - players_before as players_change, matches - matches_before as matches_change, minutes - minutes_before as minutes_change from raccoon.headline"),
 "daily": ("Players and matches per day", "The last 30 days.", "select * from raccoon.daily"),
 "retention": ("Who comes back", "Players seen again this many days after their first day, or later.", "select * from raccoon.retention"),
 "funnel": ("How far players get", "Players who reached each step.", "select * from raccoon.funnel"),
 "leaving": ("Where they stop", "The screen that was open when a visit ended.", "select * from raccoon.leaving"),
 "modes": ("Matches by kind", "Finished matches alone, daily and with friends.", "select * from raccoon.modes where what = 'mode'"),
 "twists": ("Matches by twist", "Finished matches with each twist.", "select * from raccoon.modes where what = 'twist'"),
 "raccoons": ("Raccoons people choose", "Finished matches with each raccoon.", "select * from raccoon.raccoons"),
 "gadgets": ("Gadgets", "How often each was picked up, used and hit.", "select * from raccoon.gadgets"),
 "rooms": ("Rooms", "Share of playing time in each room.", "select * from raccoon.rooms"),
 "shop": ("Outfits", "Bought, and wanted but not bought.", "select * from raccoon.shop limit 60"),
 "online": ("Playing with friends", "Tries to host or join a room, and how many worked.", "select * from raccoon.online"),
 "devices": ("Phones", "How smoothly the game runs on each model.", "select * from raccoon.devices limit 40"),
 "troubles": ("Errors and broken connections", "What went wrong, most frequent first.", "select * from raccoon.troubles"),
}
def put(name, data): (out / (name + ".json")).write_text(json.dumps(data, ensure_ascii=False))
put("meta", {"title": "Raccoon Rush: how people play"}); put("page", {"text": (here / "page.html").read_text()})
for k, (title, about, sql) in Q.items(): put("ds-" + k, {"title": title, "description": about, "source": {"kind": "call", "connector": "Supabase", "tool": "execute_sql", "args": {"project_id": project, "query": sql}, }, "langs": {"query": "sql"}})
