# Diner placemat map

The original placemat is `LastExit/Assets/Resources/LastExit/Art/diner-placemat.png`, generated with the built-in **imagegen** tool. The original generated file was copied into the project without changing its transparency. Country boundaries, state/province labels, landmark doodles, interactive stops and crayon routes are native Unity drawings laid over the paper, so their positions share the same map coordinates.

Final image prompt:

> Create a production-ready 2D game background texture: a single old American roadside diner paper placemat, viewed perfectly flat from directly above, very wide landscape 3:1 aspect ratio. Warm cream / ivory cheap fibrous paper, subtle faded grain, slightly yellowed scalloped and irregular torn distressed edges, small creases and worn corners. One recognizable brown coffee cup ring near an outside corner, a few dried ketchup smears and dots near the opposite outer edge. Modest stains only around the perimeter; leave the middle 80 percent mostly clean blank ivory so a geographic map and interactive route marks can be drawn over it in the game. The physical paper should fill almost the entire canvas, its irregular edges against a genuinely transparent background. Muted early-2000s road-trip punk scrapbook feel combined with a vintage diner placemat. No words, no lettering, no restaurant logo, no map or geographic outlines, no objects, no perspective, no drop shadow, no border frame. This is an original blank paper asset inspired by the general idea of a diner placemat, not branded restaurant art.

## Fullscreen placemat and DDs Dinner badge

Both assets were made with the built-in **imagegen** tool and copied into the project with their alpha transparency preserved. The live tour and the route preview with three tickets along the bottom use the fullscreen paper. The fictional badge is a separate UI image so the lettering stays readable.

Saved logo: `LastExit/Assets/Resources/LastExit/Art/dds-dinner-logo.png`. Mode: original image generation. Final prompt:

> Create an original fictional American roadside diner logo for a game placemat. Exact and only wording: "DDs Dinner". Keep the spelling Dinner with two n's; DDs has two capital D letters followed by a lowercase s and no apostrophe. Warm vintage 1950s diner / roadside badge identity: confident hand-lettered DDs, a clear smaller Dinner word, a small simple steaming coffee-cup symbol, subtle checkerboard ribbon or oval sign outline. Two-color screen-printed artwork in dark oxblood red and near-black brown with slight worn ink texture. Compact horizontal composition, roughly 3:1, large readable lettering at small UI size, genuinely transparent background. No paper background, no restaurant photography, no extra slogans, no additional words, no bevel, no shadow, no gradients, no existing restaurant branding. This is an original fictional DDs Dinner badge to print in a small corner of an aged diner map placemat.

Saved paper: `LastExit/Assets/Resources/LastExit/Art/diner-placemat-fullscreen.png`. Mode: image edit, using the original `diner-placemat.png` as its reference. Final prompt:

> Adapt the provided blank diner paper placemat texture into a full-screen 16:9 landscape game background. Preserve its warm ivory aged paper, fine fibers, irregular scalloped distressed edges, worn corners and dried ketchup marks near the lower left, with one ROUND coffee-cup ring near the upper-right corner. Expand the blank paper surface vertically to a 16:9 rectangle rather than stretching the stains or rings. The paper should fill nearly the entire canvas with only a very thin transparent outside margin. Leave the interior almost entirely blank and lightly textured for a large interactive country map. Keep the edges and stains modest so the country drawing remains readable. A flat top-down scan, no perspective, no words, no map, no symbols, no new objects, no logo, no shadow. Real alpha transparency outside the paper.

## Geography

`LastExit/Assets/Resources/LastExit/MapAtlas.json` contains offline U.S. state and Canadian province/territory polygons and tour-city coordinates. It is derived from Natural Earth's 1:50m data, which is [public domain](https://www.naturalearthdata.com/about/terms-of-use/).

Sources:

- [States and provinces](https://github.com/nvkelso/natural-earth-vector/blob/master/geojson/ne_50m_admin_1_states_provinces.geojson)
- [Populated places](https://github.com/nvkelso/natural-earth-vector/blob/master/geojson/ne_50m_populated_places.geojson)

To rebuild the small atlas, download those two files and run `python Unity/tools/import_geography.py --regions path/to/regions.geojson --cities path/to/cities.geojson`. The script uses only Python's standard library. Coordinates are projected to a common placemat space, simplified, and rounded. Alaska and Hawaii are displayed as insets. Canada includes the northern territories; routes use a curated subset of road-accessible southern cities. Tour distances are game estimates, not turn-by-turn driving directions.

Landmark doodles are drawn in `MapDoodles.cs`: bridge, mountain, cactus, Alamo, Rushmore, Gateway Arch, tower, guitar, Statue of Liberty torch, rocket, palm and lighthouse motifs. The country graphics and doodles remain editable C# vector drawings.
