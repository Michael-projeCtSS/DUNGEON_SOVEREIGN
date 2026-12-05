extends RefCounted

const SIZE := 9
const STEP := 2.0
const ENTRY := Vector2i(4,8)
const GOAL := Vector2i(4,3)
const BOSS := Vector2i(4,2)
const CHESTS := [Vector2i(1,1), Vector2i(7,3)]
const TORCHES := [Vector2i(1,0), Vector2i(7,0), Vector2i(0,5), Vector2i(8,6)]
const TRAP := Vector2i(6,4)
const PARTY := {"tank":Vector2i(4,5), "healer":Vector2i(3,7), "ranger":Vector2i(3,6), "mage":Vector2i(5,7), "duelist":Vector2i(5,6)}

static func inside(c: Vector2i) -> bool:
	return c.x >= 0 and c.y >= 0 and c.x < SIZE and c.y < SIZE

static func center(c: Vector2i) -> Vector3:
	return Vector3(c.x-4,0,c.y-4)*STEP

static func blocked(c: Vector2i) -> bool:
	return c == BOSS or c in CHESTS or c in TORCHES

# x,y = cell on negative side; z=0 means barrier along Z, z=1 along X.
static func edge_for(a: Vector2i, b: Vector2i) -> Vector3i:
	return Vector3i(mini(a.x,b.x),mini(a.y,b.y),0 if a.x != b.x else 1)

static func other(e: Vector3i) -> Vector2i:
	return Vector2i(e.x,e.y) + (Vector2i.RIGHT if e.z == 0 else Vector2i.DOWN)

static func edge_center(e: Vector3i) -> Vector3:
	return (center(Vector2i(e.x,e.y))+center(other(e)))*0.5

static func snap(p: Vector3) -> Vector3i:
	var f := Vector2(p.x,p.z)/STEP + Vector2(4,4)
	var c := Vector2i(f.round())
	var d := f-Vector2(c)
	if absf(d.x)>absf(d.y):
		return edge_for(c,c+Vector2i(1 if d.x>=0 else -1,0))
	return edge_for(c,c+Vector2i(0,1 if d.y>=0 else -1))
