"""Build Unity's small offline atlas from Natural Earth's public-domain GeoJSON.

Usage: python Unity/tools/import_geography.py --regions path.geojson --cities path.geojson
Source: https://github.com/nvkelso/natural-earth-vector/tree/master/geojson
No third-party Python packages are required. This never reads music or private game files.
"""
import argparse
import json
import math
import unicodedata
from pathlib import Path


def plain(value):
    return "".join(c for c in unicodedata.normalize("NFKD", value or "") if not unicodedata.combining(c))


def albers(point, country):
    lon, lat = point
    a, b, origin = (29.5, 45.5, 37.5) if country == "US" else (50, 70, 55)
    a, b, origin, lat = map(math.radians, (a, b, origin, lat))
    n = (math.sin(a) + math.sin(b)) / 2
    c = math.cos(a) ** 2 + 2 * n * math.sin(a)
    rho = math.sqrt(c - 2 * n * math.sin(lat)) / n
    rho0 = math.sqrt(c - 2 * n * math.sin(origin)) / n
    theta = n * math.radians(lon + 96)
    return rho * math.sin(theta), rho * math.cos(theta) - rho0


def simplify(points, tolerance=.7):
    if len(points) <= 3:
        return points
    a, b = points[0], points[-1]
    dx, dy = b[0] - a[0], b[1] - a[1]
    length = dx * dx + dy * dy
    distances = []
    for x, y in points[1:-1]:
        t = max(0, min(1, ((x - a[0]) * dx + (y - a[1]) * dy) / length)) if length else 0
        distances.append(math.hypot(x - a[0] - t * dx, y - a[1] - t * dy))
    if distances and max(distances) > tolerance:
        index = distances.index(max(distances)) + 1
        return simplify(points[:index + 1], tolerance)[:-1] + simplify(points[index:], tolerance)
    return [a, b]


def rings(feature):
    geometry = feature["geometry"]
    polygons = [geometry["coordinates"]] if geometry["type"] == "Polygon" else geometry["coordinates"]
    return [polygon[0] for polygon in polygons]


def point_dict(point):
    return {"x": round(point[0], 2), "y": round(point[1], 2)}


def build(regions, cities, country):
    features = [f for f in regions if f["properties"].get("iso_3166_2", "").startswith(country + "-")]
    core = [f for f in features if f["properties"]["postal"] not in ("AK", "HI")]
    projected = [albers(p, country) for f in core for ring in rings(f) for p in ring]
    bounds = min(p[0] for p in projected), min(p[1] for p in projected), max(p[0] for p in projected), max(p[1] for p in projected)

    def fit(point, limits, box):
        x0, y0, x1, y1 = limits
        bx, by, bw, bh = box
        scale = min(bw / (x1 - x0), bh / (y1 - y0))
        return (bx + (bw - (x1 - x0) * scale) / 2 + (point[0] - x0) * scale,
                by + (bh - (y1 - y0) * scale) / 2 + (point[1] - y0) * scale)

    def position(point, abbr):
        if country == "US" and abbr in ("AK", "HI"):
            # Insets retain every state's outline, with the Aleutians wrapped across the dateline.
            lon, lat = point
            if lon > 0:
                lon -= 360
            box = (45, 292, 155, 117) if abbr == "AK" else (190, 360, 78, 48)
            limits = (-180, -72, -129, -51) if abbr == "AK" else (-161, -23, -154, -18)
            return fit((max(-180, lon), -lat), limits, box)
        return fit(albers(point, country), bounds, (242, 42, 690, 354))

    output = {"id": country, "regions": [], "places": []}
    names = {}
    for feature in features:
        properties = feature["properties"]
        abbr = properties["postal"]
        names[plain(properties["name"])] = (abbr, plain(properties["name"]))
        polygons = []
        for ring in rings(feature):
            points = [position(p, abbr) for p in ring]
            if max(p[0] for p in points) - min(p[0] for p in points) < 1 and max(p[1] for p in points) - min(p[1] for p in points) < 1:
                continue
            points = simplify(points)
            if len(points) >= 4:
                polygons.append({"points": [point_dict(p) for p in points]})
        label = position((properties["longitude"], properties["latitude"]), abbr)
        output["regions"].append({"abbr": abbr, "name": plain(properties["name"]), "label": point_dict(label), "polygons": polygons})

    for feature in cities:
        p = feature["properties"]
        if p.get("ISO_A2") != country or plain(p.get("ADM1NAME")) not in names:
            continue
        abbr, region = names[plain(p["ADM1NAME"])]
        if abbr in ("AK", "HI", "NU") or (country == "CA" and (p["LATITUDE"] > 58 or plain(p["NAME"]) in ("Churchill", "Fort Severn", "Nain", "Kuujjuarapik"))):
            continue
        # Keep representative, road-accessible Canadian cities; the whole country is still drawn.
        xy = position(feature["geometry"]["coordinates"], abbr)
        output["places"].append({"city": plain(p["NAME"]), "region": region, "abbr": abbr,
                                 **point_dict(xy), "latitude": round(p["LATITUDE"], 5), "longitude": round(p["LONGITUDE"], 5)})
    return output


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--regions", required=True)
    parser.add_argument("--cities", required=True)
    args = parser.parse_args()
    region_data = json.loads(Path(args.regions).read_text(encoding="utf8"))["features"]
    city_data = json.loads(Path(args.cities).read_text(encoding="utf8"))["features"]
    atlas = {"countries": [build(region_data, city_data, country) for country in ("US", "CA")]}
    destination = Path(__file__).resolve().parents[1] / "LastExit/Assets/Resources/LastExit/MapAtlas.json"
    destination.write_text(json.dumps(atlas, separators=(",", ":")), encoding="utf8")
    print(destination)
    for country in atlas["countries"]:
        print(country["id"], len(country["regions"]), "regions;", len(country["places"]), "tour cities")
