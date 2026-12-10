"""Generate the project's original, stylized low-poly lion model without dependencies."""

from math import cos, pi, sin
from pathlib import Path


OUT = Path(__file__).resolve().parents[1] / "Assets" / "Resources" / "ElJemLion"
OUT.mkdir(parents=True, exist_ok=True)

vertices = []
faces = []


def add_mesh(name, material, points, polygons):
    start = len(vertices) + 1
    vertices.extend(points)
    faces.append((name, material, [[index + start - 1 for index in polygon] for polygon in polygons]))


def ellipsoid(name, material, center, radii, rings=8, segments=12):
    cx, cy, cz = center
    rx, ry, rz = radii
    points = []
    for ring in range(rings + 1):
        latitude = -pi * 0.5 + pi * ring / rings
        y = sin(latitude)
        band = cos(latitude)
        for segment in range(segments):
            longitude = 2 * pi * segment / segments
            points.append((cx + rx * band * cos(longitude),
                           cy + ry * y,
                           cz + rz * band * sin(longitude)))
    polygons = []
    for ring in range(rings):
        for segment in range(segments):
            next_segment = (segment + 1) % segments
            a = ring * segments + segment
            b = ring * segments + next_segment
            c = (ring + 1) * segments + next_segment
            d = (ring + 1) * segments + segment
            polygons.append((a, d, c, b))
    add_mesh(name, material, points, polygons)


def cylinder_between(name, material, start, end, radius_start, radius_end=None, segments=10):
    if radius_end is None:
        radius_end = radius_start
    ax, ay, az = start
    bx, by, bz = end
    direction = (bx - ax, by - ay, bz - az)
    length = sum(value * value for value in direction) ** 0.5
    direction = tuple(value / length for value in direction)
    helper = (0.0, 0.0, 1.0) if abs(direction[1]) > 0.92 else (0.0, 1.0, 0.0)
    u = (direction[1] * helper[2] - direction[2] * helper[1],
         direction[2] * helper[0] - direction[0] * helper[2],
         direction[0] * helper[1] - direction[1] * helper[0])
    u_len = sum(value * value for value in u) ** 0.5
    u = tuple(value / u_len for value in u)
    v = (direction[1] * u[2] - direction[2] * u[1],
         direction[2] * u[0] - direction[0] * u[2],
         direction[0] * u[1] - direction[1] * u[0])
    points = []
    for center, radius in ((start, radius_start), (end, radius_end)):
        for segment in range(segments):
            angle = 2 * pi * segment / segments
            points.append(tuple(center[i] + radius * (u[i] * cos(angle) + v[i] * sin(angle)) for i in range(3)))
    polygons = []
    for segment in range(segments):
        next_segment = (segment + 1) % segments
        polygons.append((segment, next_segment, segments + next_segment, segments + segment))
    polygons.append(tuple(reversed(range(segments))))
    polygons.append(tuple(segments + segment for segment in range(segments)))
    add_mesh(name, material, points, polygons)


# The model faces +Z. The separate named forms let LionProceduralAnimator move the head and tail.
ellipsoid("Body", "LionCoat", (0, 0.88, -0.05), (0.43, 0.43, 0.85), 9, 14)
ellipsoid("Haunch_L", "LionCoat", (-0.3, 0.79, -0.48), (0.34, 0.42, 0.42), 8, 12)
ellipsoid("Haunch_R", "LionCoat", (0.3, 0.79, -0.48), (0.34, 0.42, 0.42), 8, 12)
ellipsoid("Shoulder_L", "LionCoat", (-0.31, 0.98, 0.42), (0.32, 0.42, 0.4), 8, 12)
ellipsoid("Shoulder_R", "LionCoat", (0.31, 0.98, 0.42), (0.32, 0.42, 0.4), 8, 12)

ellipsoid("Mane", "LionMane", (0, 1.16, 0.63), (0.65, 0.67, 0.61), 10, 16)
for i in range(12):
    angle = 2 * pi * i / 12
    x = 0.53 * cos(angle)
    y = 1.17 + 0.54 * sin(angle)
    z = 0.62 + 0.12 * sin(angle * 2)
    tip = (x * 1.24, y + 0.13 * sin(angle), z + (0.13 if i % 3 == 0 else 0.0))
    cylinder_between("ManeTuft_%02d" % i, "LionMane", (x, y, z), tip, 0.15, 0.015, 7)

ellipsoid("Head", "LionCoat", (0, 1.42, 1.02), (0.38, 0.37, 0.40), 9, 14)
ellipsoid("Muzzle_L", "LionMuzzle", (-0.12, 1.22, 1.34), (0.17, 0.13, 0.19), 7, 10)
ellipsoid("Muzzle_R", "LionMuzzle", (0.12, 1.22, 1.34), (0.17, 0.13, 0.19), 7, 10)
ellipsoid("Nose", "LionDark", (0, 1.30, 1.49), (0.12, 0.075, 0.09), 6, 10)
ellipsoid("Jaw", "LionMuzzle", (0, 1.11, 1.31), (0.19, 0.08, 0.17), 6, 10)
for side in (-1, 1):
    label = "L" if side < 0 else "R"
    ellipsoid("Eye_" + label, "LionEye", (side * 0.19, 1.50, 1.365), (0.052, 0.052, 0.035), 6, 8)
    ellipsoid("Ear_" + label, "LionMane", (side * 0.33, 1.71, 0.89), (0.14, 0.15, 0.14), 7, 10)
    ellipsoid("EarInner_" + label, "LionDark", (side * 0.34, 1.70, 1.015), (0.075, 0.09, 0.035), 6, 8)

for side in (-1, 1):
    label = "L" if side < 0 else "R"
    for front in (False, True):
        leg = ("Front" if front else "Back") + "Leg_" + label
        x = side * (0.31 if front else 0.29)
        z = 0.46 if front else -0.60
        hip = (x, 0.70 if front else 0.64, z)
        knee = (x + side * (0.03 if not front else 0.0), 0.36, z + (0.02 if front else -0.08))
        ankle = (x, 0.13, z + (0.08 if front else -0.12))
        cylinder_between(leg + "Upper", "LionCoat", hip, knee, 0.18, 0.13)
        cylinder_between(leg + "Lower", "LionCoat", knee, ankle, 0.13, 0.09)
        ellipsoid(leg + "Paw", "LionPaw", (x, 0.105, ankle[2] + 0.09), (0.16, 0.11, 0.22), 6, 10)

tail_points = [(0, 1.05, -0.72), (0.05, 0.93, -1.02), (0.10, 0.76, -1.31), (0.10, 0.58, -1.53)]
for index in range(len(tail_points) - 1):
    cylinder_between("TailSegment_%d" % index, "LionCoat", tail_points[index], tail_points[index + 1], 0.085 - index * 0.012, 0.07 - index * 0.012, 8)
ellipsoid("Tail", "LionDark", (0.10, 0.50, -1.60), (0.14, 0.20, 0.16), 6, 8)

lines = ["# Original El Jem stylized low-poly lion; units are metres.", "mtllib ElJem_Lion.mtl"]
for x, y, z in vertices:
    lines.append("v %.5f %.5f %.5f" % (x, y, z))
offset = 0
for name, material, polygons in faces:
    lines.extend(["o " + name, "usemtl " + material, "s off"])
    for polygon in polygons:
        lines.append("f " + " ".join(str(index) for index in polygon))
    offset += len(polygons)

(OUT / "ElJem_Lion.obj").write_text("\n".join(lines) + "\n", encoding="utf-8")
(OUT / "ElJem_Lion.mtl").write_text(
    "newmtl LionCoat\nKd 0.73 0.50 0.24\nKa 0.15 0.10 0.05\nKs 0.08 0.06 0.04\nNs 12\n\n"
    "newmtl LionMane\nKd 0.38 0.18 0.09\nKa 0.12 0.05 0.02\nKs 0.06 0.03 0.02\nNs 8\n\n"
    "newmtl LionMuzzle\nKd 0.76 0.60 0.42\nKa 0.15 0.11 0.08\nKs 0.08 0.06 0.04\nNs 10\n\n"
    "newmtl LionPaw\nKd 0.34 0.23 0.13\nKa 0.08 0.05 0.02\nKs 0.05 0.03 0.02\nNs 6\n\n"
    "newmtl LionDark\nKd 0.16 0.09 0.05\nKa 0.04 0.02 0.01\nKs 0.04 0.03 0.02\nNs 5\n\n"
    "newmtl LionEye\nKd 0.035 0.025 0.018\nKa 0.01 0.01 0.01\nKs 0.2 0.2 0.2\nNs 32\n",
    encoding="utf-8",
)
print("Wrote %s (%d vertices, %d mesh groups)" % (OUT / "ElJem_Lion.obj", len(vertices), len(faces)))
