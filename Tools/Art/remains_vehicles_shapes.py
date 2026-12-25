"""The side, plan and section curves of the wrecked cars: European vehicles of the 1970s, no particular make.

Metres, the front faces -Y, z = 0 is the road with sound tyres."""
from dataclasses import dataclass, field


@dataclass(frozen=True)
class Curve:
    """A profile through (y, value) points; a third element True makes the point a crease."""
    points: tuple

    def __call__(self, y):
        points = self.points
        if y <= points[0][0]:
            return points[0][1]
        if y >= points[-1][0]:
            return points[-1][1]
        i = next(k for k in range(len(points) - 1) if y <= points[k + 1][0])
        (a, va), (b, vb) = points[i][:2], points[i + 1][:2]
        width = b - a
        t = (y - a) / width
        m0, m1 = self._slope(i, i + 1) * width, self._slope(i + 1, i) * width
        t2, t3 = t * t, t * t * t
        return ((2 * t3 - 3 * t2 + 1) * va + (t3 - 2 * t2 + t) * m0
                + (-2 * t3 + 3 * t2) * vb + (t3 - t2) * m1)

    def _slope(self, i, towards):
        """At point i, for the segment to `towards`."""
        points = self.points
        sharp = len(points[i]) > 2 and points[i][2]
        if sharp or i in (0, len(points) - 1):
            a, b = sorted((i, towards))
        else:
            a, b = i - 1, i + 1
        return (points[b][1] - points[a][1]) / (points[b][0] - points[a][0])


@dataclass(frozen=True)
class CarShape:
    sill: Curve  # underside of the body
    belt: Curve  # shoulder line, where the glass starts
    deck: Curve  # centreline of bonnet and boot, under the glasshouse the cowl height
    top: Curve  # centreline of the whole silhouette
    half_width: Curve
    wheel_ys: tuple
    wheel_radius: float
    arch_radius: float
    track: float  # half the distance between the wheels of one axle
    roof_half_width: float
    glass_height: float  # top - deck at which the pillars are fully leant in
    side_windows: tuple  # (y from, y to)
    screens: tuple  # (y from, y to) across the roof curve
    doors: dict = field(default_factory=dict)  # name: (side -1/+1, y from, y to)
    bonnet: tuple = None  # (y from, y to)
    boot: tuple = None
    # The sheet the whole skin is unrolled onto: its width, where the centreline lies and where the end panels start.
    atlas_metres: float = 4.8
    atlas_middle: float = 2.0
    atlas_end_row: float = 3.95

    @property
    def cowl(self):
        """Where the bonnet meets the windscreen."""
        return next(p[0] for p in self.deck.points if len(p) > 2 and p[2])

    @property
    def front(self):
        return self.top.points[0][0]

    @property
    def rear(self):
        return self.top.points[-1][0]

    def breakpoints(self):
        """Ys that must be grid lines, so openings and panels end where drawn."""
        ys = [y for span in (*self.side_windows, *self.screens, self.bonnet, self.boot) if span for y in span]
        ys += [y for _, a, b in self.doors.values() for y in (a, b)]
        ys += [p[0] for curve in (self.top, self.deck) for p in curve.points if len(p) > 2 and p[2]]
        return ys


def _four_doors(front, pillar, back):
    return {"front_left": (-1, front, pillar), "front_right": (1, front, pillar),
            "rear_left": (-1, pillar + 0.05, back), "rear_right": (1, pillar + 0.05, back)}


SALOON = CarShape(
    sill=Curve(((-2.1, 0.36), (-1.75, 0.30), (-0.9, 0.23), (0.8, 0.23), (1.7, 0.33), (2.1, 0.40))),
    belt=Curve(((-2.1, 0.68), (-1.96, 0.75), (-0.75, 0.87), (0.3, 0.885), (1.3, 0.92), (1.95, 0.90), (2.1, 0.84))),
    deck=Curve(((-2.1, 0.69), (-2.0, 0.775), (-1.3, 0.855), (-0.74, 0.92, True), (1.33, 0.955, True),
                (1.98, 0.925), (2.1, 0.85))),
    top=Curve(((-2.1, 0.69), (-2.0, 0.775), (-1.3, 0.855), (-0.74, 0.92, True), (-0.17, 1.315), (0.15, 1.37),
               (0.6, 1.365), (0.88, 1.32), (1.33, 0.955, True), (1.98, 0.925), (2.1, 0.85))),
    half_width=Curve(((-2.1, 0.775), (-1.85, 0.815), (-1.2, 0.828), (1.2, 0.828), (1.85, 0.81), (2.1, 0.77))),
    wheel_ys=(-1.30, 1.27), wheel_radius=0.29, arch_radius=0.365, track=0.69,
    roof_half_width=0.615, glass_height=0.42,
    side_windows=((-0.60, 0.16), (0.30, 0.98)),
    screens=((-0.66, -0.22), (0.93, 1.28)),
    doors=_four_doors(-0.70, 0.21, 1.04),
    bonnet=(-2.0, -0.78), boot=(1.40, 2.02))

HATCHBACK = CarShape(
    sill=Curve(((-1.85, 0.36), (-1.55, 0.30), (-0.8, 0.23), (0.7, 0.23), (1.5, 0.32), (1.85, 0.40))),
    belt=Curve(((-1.85, 0.68), (-1.72, 0.76), (-0.72, 0.89), (0.4, 0.91), (1.4, 0.95), (1.85, 0.93))),
    deck=Curve(((-1.85, 0.69), (-1.76, 0.78), (-0.70, 0.93, True), (1.81, 0.99, True), (1.85, 0.90))),
    top=Curve(((-1.85, 0.69), (-1.76, 0.78), (-0.70, 0.93, True), (-0.10, 1.36), (0.25, 1.42), (1.05, 1.40),
               (1.42, 1.37, True), (1.81, 0.99, True), (1.85, 0.90))),
    half_width=Curve(((-1.85, 0.75), (-1.6, 0.795), (-1.0, 0.805), (1.3, 0.805), (1.85, 0.76))),
    wheel_ys=(-1.18, 1.22), wheel_radius=0.28, arch_radius=0.355, track=0.67,
    roof_half_width=0.60, glass_height=0.43,
    side_windows=((-0.55, 0.34), (0.48, 1.30)),
    screens=((-0.62, -0.15), (1.48, 1.76)),
    doors={"front_left": (-1, -0.66, 0.40), "front_right": (1, -0.66, 0.40)},
    bonnet=(-1.76, -0.74), boot=None)

VAN = CarShape(
    sill=Curve(((-2.3, 0.45), (-1.9, 0.36), (-0.9, 0.33), (1.6, 0.36), (2.3, 0.45))),
    belt=Curve(((-2.3, 0.98), (-2.15, 1.10), (-1.78, 1.17), (2.3, 1.19))),
    deck=Curve(((-2.3, 1.00), (-2.18, 1.13), (-1.80, 1.22, True), (2.3, 1.24))),
    top=Curve(((-2.3, 1.00), (-2.18, 1.13), (-1.80, 1.22, True), (-1.38, 1.83), (-1.12, 1.96), (-0.6, 2.01),
               (2.12, 2.01), (2.24, 1.97, True), (2.3, 1.86))),
    half_width=Curve(((-2.3, 0.82), (-2.05, 0.885), (-1.5, 0.90), (2.1, 0.90), (2.3, 0.86))),
    wheel_ys=(-1.55, 1.40), wheel_radius=0.33, arch_radius=0.41, track=0.75,
    roof_half_width=0.79, glass_height=0.74,
    side_windows=((-1.60, -0.82),),
    screens=((-1.73, -1.42),),
    doors={"cab_left": (-1, -1.68, -0.74), "cab_right": (1, -1.68, -0.74), "slide_right": (1, -0.66, 0.42)},
    bonnet=(-2.18, -1.84), boot=None,
    atlas_metres=7.0, atlas_middle=2.7, atlas_end_row=5.35)
