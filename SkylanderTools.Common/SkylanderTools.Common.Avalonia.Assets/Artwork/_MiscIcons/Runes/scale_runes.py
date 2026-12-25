from pathlib import Path
import xml.etree.ElementTree as ET
import subprocess
import tempfile

INPUT_FOLDER = Path("./runes")
OUTPUT_FOLDER = Path("./runes-scaled")

OLD_SIZE = 350
NEW_SIZE = 1000
SCALE = NEW_SIZE / OLD_SIZE

SVG_NAMESPACE = "http://www.w3.org/2000/svg"
ET.register_namespace("", SVG_NAMESPACE)

OUTPUT_FOLDER.mkdir(parents=True, exist_ok=True)

for input_path in INPUT_FOLDER.glob("*.svg"):
    tree = ET.parse(input_path)
    root = tree.getroot()

    # Set the new SVG coordinate system.
    root.set("width", str(NEW_SIZE))
    root.set("height", str(NEW_SIZE))
    root.set("viewBox", f"0 0 {NEW_SIZE} {NEW_SIZE}")

    # Move all existing SVG elements into a scaled group.
    scaled_group = ET.Element(
        f"{{{SVG_NAMESPACE}}}g",
        {"transform": f"scale({SCALE})"}
    )

    existing_children = list(root)

    for child in existing_children:
        root.remove(child)
        scaled_group.append(child)

    root.append(scaled_group)

    temporary_path = Path(tempfile.gettempdir()) / input_path.name
    tree.write(
        temporary_path,
        encoding="utf-8",
        xml_declaration=True
    )

    output_path = OUTPUT_FOLDER / input_path.name

    # Scour rewrites and simplifies the SVG.
    subprocess.run(
        [
            "scour",
            "-i", str(temporary_path),
            "-o", str(output_path),
            "--enable-viewboxing",
            "--enable-id-stripping",
            "--shorten-ids",
            "--indent=none",
        ],
        check=True
    )

    print(f"Converted: {input_path.name}")