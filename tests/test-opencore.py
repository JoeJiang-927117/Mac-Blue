"""Validate the stock x86-64 reims-util EFI/OC/config.plist, never a VM disk."""
import argparse
import hashlib
import plistlib
import subprocess


class UniqueKeys(dict):
    def __setitem__(self, key, value):
        if key in self:
            raise ValueError(f"Duplicate plist key: {key}")
        super().__setitem__(key, value)


def check_entry(entry):
    if entry["Enabled"] is not True or entry["Arch"] != "x86_64":
        raise ValueError("Expected an enabled x86_64 entry")
    for field in ("MinKernel", "MaxKernel"):
        if entry[field]:
            bound = tuple(map(int, entry[field].split(".")))
            if len(bound) != 3 or (field == "MinKernel" and bound > (25, 4, 0)) or (
                field == "MaxKernel" and bound < (25, 4, 0)
            ):
                raise ValueError(f"{field} excludes Darwin 25.4.0")


def validate(kernel):
    # Exact order also rejects repeated bundles and a second VM compatibility kext.
    bundles = ["Graft.kext", "ReimsGraphics.kext", "RgfxGate.kext"]
    if [item["BundlePath"] for item in kernel["Add"]] != bundles:
        raise ValueError("Unexpected Kernel/Add list or order")
    for entry in kernel["Add"] + kernel["Patch"]:
        check_entry(entry)

    # SHA-256(Find || Replace) for the two complementary kernel patches in
    # steelbrain/reims-util fbf681d. Ignore comment changes, never apply twice.
    expected = [
        "bdd74b53c9065d3b1fc8dadc2cd539bc5a738acdea6142b534989c41409531f6",
        "8d972ca9d4d717c51280b0bab293e22507d62e750fdcae7adcb8a92829665f37",
    ]
    actual = []
    for patch in kernel["Patch"]:
        if (patch["Identifier"] != "kernel" or patch["Count"] != 1
                or len(patch["Find"]) != len(patch["Replace"])
                or any(patch[key] for key in ("Mask", "ReplaceMask", "Skip", "Base", "Limit"))):
            raise ValueError("Unexpected kernel patch parameters")
        actual.append(hashlib.sha256(patch["Find"] + patch["Replace"]).hexdigest())
    if actual != expected:
        raise ValueError("Missing, altered or duplicate Kernel/Patch entries")
    mask = kernel["Emulate"]["Cpuid1Mask"]
    if len(mask) != 16 or mask[11] & 0x80:
        raise ValueError("Unexpected OpenCore CPUID leaf 1 ECX override")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("plist")
    parser.add_argument("--ocvalidate", default="ocvalidate")
    args = parser.parse_args()
    with open(args.plist, "rb") as stream:
        validate(plistlib.load(stream, dict_type=UniqueKeys)["Kernel"])
    subprocess.run([args.ocvalidate, args.plist], check=True)
    print("PASS  OpenCore, Darwin 25.4.0, GPU kext order and unique kernel patches")
