"""Invites friends as internal TestFlight testers through the App Store Connect API. Run by .github/workflows/testers.yml.

The log of a public repository is public, so nothing personal is printed: friends are "friend 1", "friend 2", and
Apple's error texts have email addresses removed. People who already are on the team are never changed.
Without a TESTERS secret it only checks that the key may do this.
"""
import json, os, re, sys, time, urllib.error, urllib.parse, urllib.request
import jwt

API, MAIL = "https://api.appstoreconnect.apple.com/v1/", re.compile(r"[^\s,;<>()\"']+@[^\s,;<>()\"']+\.[A-Za-z]{2,}")
failed = False


def call(method, path, body=None, **query):
    now = int(time.time())
    token = jwt.encode({"iss": os.environ["ISSUER"], "iat": now, "exp": now + 600, "aud": "appstoreconnect-v1"}, os.environ["KEY"], "ES256", {"kid": os.environ["KEY_ID"]})
    r = urllib.request.Request(API + path + ("?" + urllib.parse.urlencode(query) if query else ""), json.dumps(body).encode() if body else None, {"Authorization": "Bearer " + token, "Content-Type": "application/json"}, method=method)
    try:
        with urllib.request.urlopen(r, timeout=60) as a: return a.status, json.loads(a.read() or b"{}")
    except urllib.error.HTTPError as e:
        try: errors = json.loads(e.read())["errors"]
        except (ValueError, KeyError): errors = [{"code": "unknown"}]
        return e.code, {"errors": errors}


def why(answer): return MAIL.sub("(email)", "; ".join(f"{e.get('code')}: {e.get('detail', e.get('title', ''))}" for e in answer["errors"]))


def problem(text):
    global failed; failed = True; print("::error::" + text)


def friends():
    for line in re.split(r"[\n]+", os.environ.get("TESTERS", "")):
        m = MAIL.search(line)
        if not m:
            if line.strip(): problem("A line in TESTERS has no email address.")
            continue
        name = re.sub(r"[^\w\s'-]", " ", line[:m.start()] + " " + line[m.end():]).split()
        yield m.group().lower(), name[0] if name else "Raccoon", " ".join(name[1:]) or "Friend"


def main():
    code, a = call("GET", "apps", **{"filter[bundleId]": os.environ["BUNDLE_ID"]})
    if code != 200 or not a["data"]: return problem(f"Can't find the app ({code}): {why(a) if 'errors' in a else 'no app with this bundle ID'}")
    app = a["data"][0]["id"]
    code, a = call("GET", "betaGroups", **{"filter[app]": app, "filter[isInternalGroup]": "true"})
    groups = a.get("data", []); groups.sort(key=lambda g: not g["attributes"].get("hasAccessToAllBuilds"))
    print(f"Internal test groups: {len(groups)}" + (f", new builds arrive by themselves: {bool(groups[0]['attributes'].get('hasAccessToAllBuilds'))}" if groups else ""))
    if not groups: problem("There is no internal group yet.")
    for what in "users", "userInvitations":
        code, a = call("GET", what, limit=1); print(f"Key may read {what}: {code == 200}")
        if code != 200: problem(f"{what} ({code}): {why(a)}")
    if failed: return
    people = list(friends())
    if not people: return print("No TESTERS secret, so nobody was invited.")

    # Adding someone twice gives an error that says nothing useful, so the group's own list decides who is in.
    def members():
        code, a = call("GET", f"betaGroups/{groups[0]['id']}/betaTesters", limit=200)
        if code != 200: problem(f"Can't read the test group ({code}): {why(a)}"); return None
        return {(t["attributes"].get("email") or "").lower(): t["attributes"].get("state") for t in a["data"]}

    inside = members()
    if inside is None: return
    for i, (mail, first, last) in enumerate(people, 1):
        who = f"friend {i} of {len(people)}"
        if mail in inside: print(f"{who}: accepted, and is in the test group (TestFlight says {inside[mail]})"); continue
        code, a = call("GET", "users", **{"filter[username]": mail})
        if code == 200 and a["data"]:
            code, a = call("POST", "betaTesters", {"data": {"type": "betaTesters", "attributes": {"email": mail, "firstName": first, "lastName": last}, "relationships": {"betaGroups": {"data": [{"type": "betaGroups", "id": groups[0]["id"]}]}}}})
            if code == 201 or mail in (members() or {}): print(f"{who}: accepted, and is in the test group (just added)")
            else: problem(f"{who}: accepted, but could not be added to the group ({code}): {why(a)}")
            continue
        code, a = call("GET", "userInvitations", **{"filter[email]": mail})
        if code == 200 and a["data"]: print(f"{who}: invited, has not accepted yet"); continue
        # Marketing is the smallest role that can test, and only this app is visible.
        code, a = call("POST", "userInvitations", {"data": {"type": "userInvitations", "attributes": {"email": mail, "firstName": first, "lastName": last, "roles": ["MARKETING"], "allAppsVisible": False, "provisioningAllowed": False}, "relationships": {"visibleApps": {"data": [{"type": "apps", "id": app}]}}}})
        if code != 201: problem(f"{who}: not invited ({code}): {why(a)}"); continue
        if a["data"]["attributes"].get("allAppsVisible"):
            code, _ = call("DELETE", "userInvitations/" + a["data"]["id"]); problem(f"{who}: Apple would have shown them all apps, so the invitation was taken back ({code})"); continue
        print(f"{who}: invitation sent")


main()
sys.exit(failed)
