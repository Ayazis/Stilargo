"""A house between neighbours may not reach into them: whatever projects past its party lines (cornice ends, verge
tiles, weeds) is pressed back onto them. The neighbours hide where it happens."""


def keep_within_party_lines(obj, lines):
    """Moves every vertex of obj that lies past a party line back onto it. lines: (min x, max x, max y); the front is
    never a party side."""
    left, right, back = lines
    for vertex in obj.data.vertices:
        vertex.co.x = min(max(vertex.co.x, left), right)
        vertex.co.y = min(vertex.co.y, back)
