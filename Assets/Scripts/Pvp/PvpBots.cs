using System.Collections.Generic;
using UnityEngine;

// v1.7: els bots. Només corren al PC de l'amfitrió. Saben:
//  · buscar el camí i repartir-se pels camins del mapa (no van tots en fila)
//  · disparar a qui veuen avançant-se al seu moviment, amb temps de reacció i un poc de mala punteria
//  · esquivar les bales que els venen de cara i no quedar-se quiets
//  · retirar-se amb poca vida cap a una cura o un matoll
//  · defensar el seu nexe quan reben colps, escortar qui porta la bandera i recuperar la seua
//  · al battle royale: obrir cofres, quedar-se l'arma millor i eixir de la zona verinosa a temps
public class PvpBots : MonoBehaviour
{
    public const float Speed = 3.6f, SightRange = 9f, ReactionTime = .4f, AimError = 8f, CooldownPenalty = 1.4f, Radius = .3f;
    const float DodgeSight = 4.2f, DodgeTime = .26f;

    class Brain
    {
        public int id, slot, target;
        public Vector2 position, aim = Vector2.right, lastPosition, lanePoint, dodge, dodgeFrom;
        public List<Vector2> path = new List<Vector2>();
        public int step;
        public float repathAt, nextShot, seenSince = -1f, strafeUntil, strafeSign = 1f, chestWork, stuckFor, dodgeUntil, dodgeCooldown, skill = 1f;
        public bool alive, laneDone = true, retreating;
        public WeaponData weapon, ranged, close;
        public Chest chest;
        public readonly HashSet<int> judged = new HashSet<int>(); // bales que ja ha decidit si esquiva
    }

    readonly Dictionary<int, Brain> brains = new Dictionary<int, Brain>();
    readonly Dictionary<int, (Vector2 at, float when, Vector2 speed)> tracks = new Dictionary<int, (Vector2, float, Vector2)>();
    readonly int[] nexusSeen = { PvpMatch.NexusMaxHealth, PvpMatch.NexusMaxHealth };
    readonly float[] nexusHurtAt = { -99f, -99f };
    PvpMatch match;
    static NetSession S => NetSession.Instance;

    public int ShotsFired { get; private set; }
    public int Dodges { get; private set; }
    public int Retreats { get; private set; }
    public int Defences { get; private set; }

    public static PvpBots Attach(PvpMatch owner)
    {
        var bots = owner.gameObject.AddComponent<PvpBots>();
        bots.match = owner;
        return bots;
    }

    public Vector2? PositionOf(int id) => brains.TryGetValue(id, out var b) ? b.position : (Vector2?)null;

    internal void DropOnDeath(int id)
    {
        if (!brains.TryGetValue(id, out var brain)) return;
        var from = (Vector3)brain.position;
        var weapons = new HashSet<WeaponData> { brain.ranged, brain.close };
        foreach (var weapon in weapons)
        {
            if (weapon == null || match.IsTeamStartingWeapon(weapon)) continue;
            ItemPickup.Spawn(weapon, from, from + (Vector3)(Random.insideUnitCircle.normalized * .8f));
            if (brain.ranged == weapon) brain.ranged = null;
            if (brain.close == weapon) brain.close = null;
            if (brain.weapon == weapon) brain.weapon = null;
        }
    }

    Brain Get(NetPlayer player, PvpMatch.Fighter fighter)
    {
        if (brains.TryGetValue(player.id, out var brain)) return brain;
        brain = new Brain { id = player.id, slot = match.SlotOf(fighter), skill = Random.Range(.85f, 1.18f) };
        if (match.Mode == RoomMode.BattleRoyale)
        {
            string[] options = { "Pistola", "Revolver", "Pistola" };
            brain.ranged = NetCoop.Weapon(options[player.id % options.Length]);
            brain.close = brain.ranged;
        }
        else if (match.Mode == RoomMode.Duel)
        {   // 1 contra 1: el bot juga amb les armes triades (la primera de lluny, la segona de prop)
            var names = S.DuelLoadout;
            brain.ranged = NetCoop.Weapon(names[0]);
            brain.close = NetCoop.Weapon(names[Mathf.Min(1, names.Length - 1)]);
        }
        else
        {
            brain.ranged = NetCoop.Weapon("Pistola");
            brain.close = NetCoop.Weapon("Escopeta");
        }
        brain.weapon = brain.ranged;
        brains[player.id] = brain;
        return brain;
    }

    // v1.7.1: en acabar la preparació del 1 contra 1, els bots agafen les armes triades
    public void RefreshDuelWeapons()
    {
        var names = S.DuelLoadout;
        foreach (var brain in brains.Values)
        {
            brain.ranged = NetCoop.Weapon(names[0]);
            brain.close = NetCoop.Weapon(names[Mathf.Min(1, names.Length - 1)]);
            brain.weapon = brain.ranged;
        }
    }

    void Update()
    {
        if (match == null || !NetSession.IsHost || NetCoop.GroupPaused || !TileNav.Ready()) return;
        float dt = Mathf.Min(Time.deltaTime, .05f);
        Watch();
        foreach (var player in new List<NetPlayer>(S.Players.Values))
        {
            if (!player.bot || !match.Fighters.TryGetValue(player.id, out var fighter)) continue;
            var brain = Get(player, fighter);
            if (!fighter.alive) { brain.alive = false; player.scene = -1; continue; }
            if (!brain.alive)
            {   // naix o reapareix al punt del seu equip i tria per on atacarà esta vegada
                brain.alive = true;
                brain.position = match.SpawnPosition(fighter);
                brain.path.Clear(); brain.target = 0; brain.chest = null; brain.retreating = false;
                ChooseLane(brain, fighter);
            }
            if (match.State == PvpMatch.Phase.Countdown) brain.position = match.SpawnPosition(fighter);
            else if (match.State == PvpMatch.Phase.Playing) Think(brain, fighter, dt);
            player.scene = NetSession.SceneToken();
            player.x = brain.position.x; player.y = brain.position.y;
            player.aim = (short)Mathf.RoundToInt(Mathf.Atan2(brain.aim.y, brain.aim.x) * Mathf.Rad2Deg);
            player.weapon = brain.weapon != null ? brain.weapon.name : "";
            player.lastPos = Time.realtimeSinceStartupAsDouble;
        }
    }

    // El que passa a la partida: a quina velocitat va cadascú i si algun nexe està rebent colps
    void Watch()
    {
        foreach (var fighter in match.Fighters.Values)
        {
            if (!fighter.alive || !match.TryPosition(fighter.id, out var at)) { tracks.Remove(fighter.id); continue; }
            if (!tracks.TryGetValue(fighter.id, out var old)) { tracks[fighter.id] = (at, Time.time, Vector2.zero); continue; }
            float since = Time.time - old.when;
            if (since < .1f) continue;
            Vector2 speed = (at - old.at) / since;
            if (speed.sqrMagnitude > 100f) speed = Vector2.zero; // ha reaparegut
            tracks[fighter.id] = (at, Time.time, Vector2.Lerp(old.speed, speed, .6f));
        }
        for (int t = 0; t < 2; t++)
        {
            if (match.NexusHealth[t] < nexusSeen[t]) nexusHurtAt[t] = Time.time;
            nexusSeen[t] = match.NexusHealth[t];
        }
    }

    // Als mapes d'equips cada bot passa per un dels camins (dalt, mig o baix)
    void ChooseLane(Brain b, PvpMatch.Fighter me)
    {
        b.laneDone = true;
        if (match.Mode == RoomMode.BattleRoyale) return;
        var size = PvpArena.Size;
        float[] heights = { .2f, .5f, .8f };
        int lane = (b.slot + Random.Range(0, 3)) % 3;
        var middle = new Vector2Int(size.x / 2 + (me.team == 0 ? -2 : 2), Mathf.RoundToInt((size.y - 1) * heights[lane]));
        var world = PvpMatch.World(middle);
        var cell = TileNav.Cell(world);
        if (TileNav.IsBlocked(cell)) cell = TileNav.NearestFree(cell, 6);
        b.lanePoint = TileNav.Center(cell);
        b.laneDone = false;
    }

    bool Enemy(PvpMatch.Fighter me, PvpMatch.Fighter other) => other.id != me.id && (match.Mode == RoomMode.BattleRoyale || other.team != me.team);

    void Think(Brain b, PvpMatch.Fighter me, float dt)
    {
        // --- A qui puc disparar? Es preferix qui està prop, qui té poca vida i qui porta la nostra bandera
        int enemyId = 0; Vector2 enemy = default; float best = float.MaxValue;
        foreach (var other in match.Fighters.Values)
        {
            if (!other.alive || !Enemy(me, other)) continue;
            if (!match.TryPosition(other.id, out var p) || match.Concealed(b.position, other.id, p)) continue; // els bots tampoc veuen dins dels matolls
            float distance = Vector2.Distance(p, b.position);
            if (distance > SightRange || !TileNav.LineOfSight(b.position, p, 0f, true)) continue;
            float score = distance + other.health * .025f - (match.Mode == RoomMode.Flag && match.CarrierOf(me.team) == other.id ? 4f : 0f) - (other.id == b.target ? 1.2f : 0f);
            if (score >= best) continue;
            best = score; enemyId = other.id; enemy = p;
        }
        if (enemyId != b.target) { b.target = enemyId; b.seenSince = Time.time; }
        bool fighting = enemyId != 0;
        int full = RunAmulets.PvpMaxHealth(me.id);

        // --- Retirada: amb poca vida i un rival a la vista, primer salvar-se
        bool wasRetreating = b.retreating;
        bool carrying = match.Mode == RoomMode.Flag && match.CarrierOf(1 - me.team) == me.id;
        b.retreating = !carrying && (me.health < full * (wasRetreating ? .55f : .32f)) && (fighting || wasRetreating);
        if (b.retreating && !wasRetreating) Retreats++;

        // --- On vaig?
        bool holdDistance;
        Vector2 goal = b.retreating ? Shelter(b, me, fighting ? enemy : b.position + b.aim, out holdDistance) : Objective(b, me, fighting, enemy, out holdDistance);
        bool nexusShot = false; Vector2 nexus = default;
        if (match.Mode == RoomMode.Nexus && !b.retreating)
        {
            nexus = PvpMatch.World(PvpArena.NexusCell(1 - me.team));
            nexusShot = Vector2.Distance(b.position, nexus) < 4.5f && TileNav.LineOfSight(b.position, nexus, 0f, true);
        }

        // --- Disparar
        if (fighting || nexusShot)
        {
            Vector2 at = fighting ? enemy : nexus + Vector2.up * .3f;
            float distance = Vector2.Distance(b.position, at);
            b.weapon = distance < 2.6f && b.close != null ? b.close : b.ranged;
            if (b.weapon != null)
            {
                if (fighting && tracks.TryGetValue(enemyId, out var track))
                {   // apunta on estarà quan arribe la bala
                    float flight = distance / Mathf.Max(6f, b.weapon.projectileSpeed);
                    at += track.speed * flight * Mathf.Clamp01(.75f * b.skill);
                }
                b.aim = (at - b.position).normalized;
                if (distance <= b.weapon.range * .95f && Time.time >= b.nextShot && (!fighting || Time.time - b.seenSince >= ReactionTime / b.skill))
                    Shoot(b, at, distance);
            }
        }

        // --- Caminar
        Vector2 move;
        LookForBullets(b, me);
        bool strafing = fighting && !holdDistance && !b.retreating && Vector2.Distance(b.position, enemy) < 5f;
        if (Time.time >= b.strafeUntil) { b.strafeUntil = Time.time + Random.Range(.35f, 1.1f); b.strafeSign = Random.value < .5f ? -1f : 1f; }
        if (Time.time < b.dodgeUntil) move = b.dodge;
        else if (strafing)
        {   // es manté a la distància de la seua arma movent-se de costat
            Vector2 toward = (enemy - b.position).normalized;
            float distance = Vector2.Distance(b.position, enemy);
            float wanted = b.close != null && b.close != b.ranged && match.Fighters[enemyId].health < 45 ? 1.6f : Mathf.Clamp((b.ranged != null ? b.ranged.range : 5f) * .55f, 2.2f, 4.2f);
            move = new Vector2(-toward.y, toward.x) * b.strafeSign + toward * Mathf.Clamp(distance - wanted, -1f, 1f);
        }
        else if (nexusShot && !fighting)
        {   // pegant al nexe es mou de costat perquè no siga una diana quieta
            Vector2 toward = (nexus - b.position).normalized;
            move = new Vector2(-toward.y, toward.x) * b.strafeSign * .5f;
        }
        else move = Follow(b, goal);
        move += Apart(b, me);

        if (move.sqrMagnitude > .01f)
        {
            float speed = Speed * (me.fast ? PvpMatch.SpeedBoost : 1f) * (Time.time < b.dodgeUntil ? 1.12f : 1f);
            Vector2 delta = move.normalized * speed * dt;
            if (!TryMove(b, delta) && !TryMove(b, new Vector2(delta.x, 0)) && !TryMove(b, new Vector2(0, delta.y))) b.strafeSign = -b.strafeSign;
            if (!fighting && !nexusShot) b.aim = move.normalized;
        }
        // Encallat contra un cantó: torna a buscar camí i es mou de costat un moment
        b.stuckFor = move.sqrMagnitude > .01f && (b.position - b.lastPosition).sqrMagnitude < .0001f ? b.stuckFor + dt : 0f;
        b.lastPosition = b.position;
        if (b.stuckFor > .5f) { b.stuckFor = 0f; b.repathAt = 0f; b.laneDone = true; TryMove(b, Random.insideUnitCircle.normalized * .35f); }

        if (!fighting && !b.retreating) OpenChest(b, dt);
        else b.chestWork = 0f;
    }

    // Una bala rival que ve cap a ell: a vegades (segons la traça de cada bot) s'aparta de costat
    void LookForBullets(Brain b, PvpMatch.Fighter me)
    {
        if (Time.time < b.dodgeUntil || Time.time < b.dodgeCooldown) return;
        foreach (var bullet in Projectile.Live)
        {
            if (bullet == null) continue;
            Vector2 from = bullet.transform.position, to = b.position - from;
            if (to.sqrMagnitude > DodgeSight * DodgeSight) continue;
            Vector2 way = bullet.Direction;
            float ahead = Vector2.Dot(to, way);
            if (ahead < .5f || Mathf.Abs(to.x * way.y - to.y * way.x) > .65f) continue;
            int shooter = bullet.ShooterId;
            if (shooter == me.id || !match.Fighters.TryGetValue(shooter, out var who) || !Enemy(me, who)) continue;
            if (!b.judged.Add(bullet.GetInstanceID())) continue;
            if (Random.value > .45f * b.skill) continue;
            Vector2 side = new Vector2(-way.y, way.x);
            if (Vector2.Dot(side, to) < 0f) side = -side;
            if (!TileNav.CircleFree(b.position + side * .8f, Radius)) side = -side;
            b.dodge = side; b.dodgeUntil = Time.time + DodgeTime; b.dodgeCooldown = Time.time + .9f / b.skill;
            Dodges++;
            return;
        }
        if (b.judged.Count > 200) b.judged.Clear();
    }

    // Dos companys no caminen l'un damunt de l'altre
    Vector2 Apart(Brain b, PvpMatch.Fighter me)
    {
        Vector2 push = Vector2.zero;
        foreach (var other in brains.Values)
        {
            if (other == b || !other.alive || !match.Fighters.TryGetValue(other.id, out var f) || Enemy(me, f)) continue;
            Vector2 away = b.position - other.position;
            float distance = away.magnitude;
            if (distance < .9f) push += (distance > .01f ? away / distance : Random.insideUnitCircle.normalized) * (.9f - distance);
        }
        return push;
    }

    // Amb poca vida: la cura més pròxima; si no n'hi ha, un matoll lluny del rival; si no, allunyar-se
    Vector2 Shelter(Brain b, PvpMatch.Fighter me, Vector2 danger, out bool hold)
    {
        hold = true;
        if (match.NearestItem(b.position, true, out var heal) && Vector2.Distance(heal, b.position) < 16f && Vector2.Distance(heal, danger) > 2.5f) return heal;
        var gen = DungeonGenerator.Instance;
        if (gen != null && gen.BushMap != null)
        {
            Vector2 bush = default; float best = 12f;
            var here = gen.ground.WorldToCell(b.position);
            for (int dx = -7; dx <= 7; dx++)
                for (int dy = -7; dy <= 7; dy++)
                {
                    var cell = here + new Vector3Int(dx, dy, 0);
                    if (!gen.HasBush(cell)) continue;
                    Vector2 at = gen.ground.GetCellCenterWorld(cell);
                    float cost = Vector2.Distance(at, b.position) - Vector2.Distance(at, danger) * .45f;
                    if (cost < best) { best = cost; bush = at; }
                }
            if (best < 12f) return bush;
        }
        if (match.Mode != RoomMode.BattleRoyale) return PvpMatch.World(PvpArena.SpawnCell(match.Mode, me.team, b.slot));
        Vector2 flee = b.position + (b.position - danger).normalized * 5f;
        return Vector2.Distance(flee, match.ZoneCentre) > match.ZoneRadius - 1f ? match.ZoneCentre : flee;
    }

    Vector2 Objective(Brain b, PvpMatch.Fighter me, bool seesEnemy, Vector2 enemy, out bool hold)
    {
        hold = false;
        int full = RunAmulets.PvpMaxHealth(me.id);
        // Poca vida i ningú a la vista: a buscar una cura
        if (me.health < full * .5f && !seesEnemy && match.NearestItem(b.position, true, out var heal) && Vector2.Distance(heal, b.position) < 14f) { hold = true; return heal; }
        // Un potenciador a prop val la pena desviar-se (menys si porta la bandera)
        if (!seesEnemy && (match.Mode != RoomMode.Flag || match.CarrierOf(1 - me.team) != me.id) && match.NearestItem(b.position, false, out var power) && Vector2.Distance(power, b.position) < 6f &&
            (me.health < full || Vector2.Distance(power, b.position) < 3f)) return power;
        if (match.Mode == RoomMode.BattleRoyale)
        {
            // La zona s'acosta: cap al centre abans que l'agafe
            if (Vector2.Distance(b.position, match.ZoneCentre) > match.ZoneRadius - 3f) { hold = true; return match.ZoneCentre; }
            if (seesEnemy) return enemy;
            if (b.chest == null || b.chest.IsOpen) b.chest = NearestClosedChest(b.position);
            if (b.chest != null) return b.chest.transform.position;
            return Wander(b, match.ZoneCentre);
        }
        int mine = me.team, other = 1 - me.team;
        if (match.Mode == RoomMode.Duel)
        {   // 1 contra 1: a per l'altre jugador, vist o no
            if (seesEnemy) return enemy;
            foreach (var f in match.Fighters.Values)
                if (f.team != mine && f.alive && match.TryPosition(f.id, out var rival)) return rival;
            return b.position;
        }
        if (match.Mode == RoomMode.Flag)
        {
            Vector2 home = PvpMatch.World(PvpArena.FlagCell(mine));
            if (match.CarrierOf(other) == me.id) { hold = true; return home; }               // porte la bandera: a casa
            if (match.CarrierOf(mine) != 0 && match.TryPosition(match.CarrierOf(mine), out var thief)) return thief; // recuperar la nostra
            int carrier = match.CarrierOf(other);
            if (carrier != 0 && match.TryPosition(carrier, out var friend))
                return seesEnemy && Vector2.Distance(enemy, friend) < 5f ? enemy : friend + new Vector2(b.slot % 2 == 0 ? 1.4f : -1.4f, b.slot % 3 - 1f); // escorta
            // Un de cada tres es queda defensant; els altres ataquen pel seu camí
            if (b.slot % 3 == 2) return seesEnemy ? enemy : home + new Vector2(mine == 0 ? 2f : -2f, 0f);
            if (!Lane(b, mine)) return b.lanePoint;
            hold = true;
            return match.FlagPosition(other);
        }
        // Nexe: si el nostre rep colps, el primer que hi arriba i un de cada tres tornen a defensar-lo
        Vector2 ownNexus = PvpMatch.World(PvpArena.NexusCell(mine));
        if (Time.time - nexusHurtAt[mine] < 4f && (b.slot % 3 == 1 || Vector2.Distance(b.position, ownNexus) < 14f))
        {
            if (Vector2.Distance(b.position, ownNexus) > 4f) { Defences++; return ownNexus + new Vector2(mine == 0 ? 2.2f : -2.2f, (b.slot % 3 - 1) * 1.5f); }
            if (seesEnemy) return enemy;
        }
        Vector2 enemyNexus = PvpMatch.World(PvpArena.NexusCell(other));
        if (seesEnemy && Vector2.Distance(enemy, b.position) < 5f) return enemy;
        if (!Lane(b, mine)) return b.lanePoint;
        return enemyNexus + new Vector2(mine == 0 ? -2.4f : 2.4f, (b.slot % 3 - 1) * 1.6f);
    }

    // True quan ja ha passat pel punt del seu camí
    bool Lane(Brain b, int team)
    {
        if (!b.laneDone && (Vector2.Distance(b.position, b.lanePoint) < 2f || (team == 0 ? b.position.x > b.lanePoint.x + .5f : b.position.x < b.lanePoint.x - .5f))) b.laneDone = true;
        return b.laneDone;
    }

    Vector2 Wander(Brain b, Vector2 around)
    {
        if (b.path.Count > 0 && b.step < b.path.Count && Time.time < b.repathAt) return b.path[b.path.Count - 1];
        return around + Random.insideUnitCircle * 8f;
    }

    Chest NearestClosedChest(Vector2 from)
    {
        Chest best = null; float distance = 18f * 18f;
        foreach (var chest in FindObjectsByType<Chest>(FindObjectsSortMode.None))
        {
            if (chest.IsOpen) continue;
            if (match.Mode == RoomMode.BattleRoyale && Vector2.Distance(chest.transform.position, match.ZoneCentre) > match.ZoneRadius - 1f) continue;
            float d = ((Vector2)chest.transform.position - from).sqrMagnitude;
            if (d < distance) { distance = d; best = chest; }
        }
        return best;
    }

    // Quant val una arma per a un bot: mal per segon, comptant una mica l'abast
    static float Worth(WeaponData w) => w == null ? 0f : w.damage * Mathf.Max(1, w.pellets) / Mathf.Max(.22f, w.cooldown) * (.6f + Mathf.Min(w.range, 9f) * .07f);

    // Quedar-se un moment al costat d'un cofre l'obri: es queda l'arma si és millor i es cura un poc
    void OpenChest(Brain b, float dt)
    {
        if (b.chest == null || b.chest.IsOpen || Vector2.Distance(b.position, b.chest.transform.position) > 1.4f) { b.chestWork = 0f; return; }
        b.chestWork += dt;
        if (b.chestWork < 1.1f) return;
        b.chestWork = 0f;
        WeaponData SwapIfBetter(WeaponData found)
        {
            if (found.melee || found.special != SpecialKind.None || Worth(found) <= Worth(b.ranged)) return found;
            var old = b.ranged;
            b.ranged = b.close = found;
            return old;
        }
        NetCoop.OpenChestForBot(b.chest, b.position, b.id, SwapIfBetter);
        b.chest = null;
    }

    Vector2 Follow(Brain b, Vector2 goal)
    {
        if (Vector2.Distance(b.position, goal) < .35f) return Vector2.zero;
        if (TileNav.LineOfSight(b.position, goal, Radius)) { b.path.Clear(); return (goal - b.position).normalized; }
        if (Time.time >= b.repathAt)
        {
            b.repathAt = Time.time + .6f + Random.value * .3f;
            b.path = TileNav.FindPath(b.position, goal);
            b.step = 0;
        }
        if (b.path.Count == 0) return (goal - b.position).normalized;
        while (b.step + 1 < b.path.Count && TileNav.LineOfSight(b.position, b.path[b.step + 1], Radius)) b.step++;
        if (Vector2.Distance(b.position, b.path[b.step]) < .15f && b.step + 1 < b.path.Count) b.step++;
        return (b.path[Mathf.Min(b.step, b.path.Count - 1)] - b.position).normalized;
    }

    bool TryMove(Brain b, Vector2 delta)
    {
        Vector2 next = b.position + delta;
        if (delta.sqrMagnitude < .0000001f || !TileNav.CircleFree(next, Radius)) return false;
        b.position = next;
        return true;
    }

    void Shoot(Brain b, Vector2 at, float distance)
    {
        var weapon = b.weapon;
        b.nextShot = Time.time + Mathf.Max(.22f, weapon.cooldown * CooldownPenalty * PvpMatch.WeaponTimeScale(weapon.name)) / b.skill;
        ShotsFired++;
        int pellets = Mathf.Max(1, weapon.pellets);
        Vector2 aim = (at - b.position).normalized;
        float most = AimError / b.skill * Mathf.Lerp(.55f, 1.15f, distance / SightRange); // de prop falla menys
        float error = Random.Range(-most, most);
        for (int i = 0; i < pellets; i++)
        {
            float spread = pellets == 1 ? 0f : Mathf.Lerp(-12f, 12f, i / (float)(pellets - 1));
            Vector2 direction = Quaternion.Euler(0, 0, error + spread) * aim;
            Vector2 from = b.position + direction * .45f;
            Vector2 end = from + direction * weapon.range;
            NetCoop.BotShot(b.id, weapon, from, direction, end);   // el que es veu (a tots els PCs)
            BotBullet.Fire(match, b.id, from, direction, weapon);  // el que fa mal (només a l'amfitrió)
        }
    }
}

// La bala d'un bot que compta: avança, es para a les parets i avisa l'amfitrió si toca un rival o el nexe.
public class BotBullet : MonoBehaviour
{
    PvpMatch match;
    int owner, damage;
    bool poison;
    Vector2 direction;
    float speed, left;

    public static void Fire(PvpMatch match, int owner, Vector2 from, Vector2 direction, WeaponData weapon)
    {
        var go = new GameObject("Bala de bot");
        go.transform.position = from;
        var bullet = go.AddComponent<BotBullet>();
        bullet.match = match; bullet.owner = owner; bullet.direction = direction.normalized;
        bullet.speed = Mathf.Max(6f, weapon.projectileSpeed); bullet.left = weapon.range;
        int fixedDamage = PvpMatch.WeaponPvpDamage(weapon.name, weapon.damage); // Sniper i Arc: 50, com als jugadors (abans un bot en feia 48)
        bullet.damage = fixedDamage > 0 ? fixedDamage : PvpMatch.ScaleDamage(weapon.damage);
        bullet.poison = weapon.projectileEffect == ProjectileEffect.Poison;
    }

    void FixedUpdate()
    {
        if (match == null || !match.Fighters.TryGetValue(owner, out var shooter)) { Destroy(gameObject); return; }
        float step = Mathf.Min(left, speed * Time.fixedDeltaTime);
        // En trossos curts perquè no travesse ningú
        int parts = Mathf.Max(1, Mathf.CeilToInt(step / .2f));
        for (int i = 0; i < parts; i++)
        {
            Vector2 next = (Vector2)transform.position + direction * (step / parts);
            if (TileNav.IsBlocked(TileNav.Cell(next), ignoreWater: true, overHazardousLiquid: true)) { Destroy(gameObject); return; }
            transform.position = next;
            foreach (var other in match.Fighters.Values)
            {
                if (other.id == owner || !other.alive || (match.Mode != RoomMode.BattleRoyale && other.team == shooter.team)) continue;
                if (!match.TryPosition(other.id, out var p) || (p - next).sqrMagnitude > .16f) continue;
                match.ApplyHit(owner, other.id, damage, poison);
                Destroy(gameObject); return;
            }
            if (match.Mode == RoomMode.Nexus)
            {
                int enemy = 1 - shooter.team;
                if (Vector2.Distance(next, PvpMatch.World(PvpArena.NexusCell(enemy)) + Vector2.up * .3f) < .7f)
                { match.ApplyHit(owner, -(enemy + 1), damage); Destroy(gameObject); return; }
            }
        }
        left -= step;
        if (left <= .01f) Destroy(gameObject);
    }
}
