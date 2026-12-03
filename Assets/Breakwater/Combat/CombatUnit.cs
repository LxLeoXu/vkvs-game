using System;
using UnityEngine;

namespace Breakwater.Combat
{
    public enum UnitOrder { Idle, Moving, Following, Attacking, Defending, Returning, Patrol, Docked, Assault }
    public enum ShipClass { Corvette, Frigate, Destroyer, Cruiser, Battleship, Carrier, Fighter }

    [Serializable]
    public class UnitStats
    {
        public ShipClass type;
        public float health = 300, speed = 12, turnSpeed = 55, range = 70, cooldown = 2, damage = 22, radius = 7;
        public UnitStats(ShipClass type, float health, float speed, float turn, float range, float cooldown, float damage, float radius)
        { this.type = type; this.health = health; this.speed = speed; turnSpeed = turn; this.range = range; this.cooldown = cooldown; this.damage = damage; this.radius = radius; }
    }

    public sealed class CombatUnit : MonoBehaviour
    {
        public UnitStats stats;
        public bool enemy;
        public bool islandGuard, purchased;
        public float health;
        public UnitOrder order;
        public Vector3 destination, patrolOrigin;
        public CombatUnit target, follow;
        public Vector3 followOffset;
        public SquadronController squadron;
        public Transform visual;
        public CombatGameManager game;
        public LineRenderer ring, rangeRing;
        public bool Alive => health > 0;
        public string DisplayName => stats.type.ToString();
        public bool Air => stats.type == ShipClass.Fighter;
        public float MoveSpeed => stats.speed * (Air ? 1f : 2f);
        public bool Docked => order == UnitOrder.Docked;
        public bool Direct => game.controlled == this;
        public float Altitude => Air ? 15 : 0;
        float shotTimer, throttle = .65f;
        public float hitFlash;

        public void Command(UnitOrder next, Vector3 point, CombatUnit victim = null)
        { if (!Alive || Docked) return; order = next; destination = point; target = victim; patrolOrigin = transform.position; }

        public void Tick(float dt)
        {
            if (!Alive || Docked) return;
            shotTimer -= dt; hitFlash = Mathf.Max(0, hitFlash - dt);
            if (target && (!target.Alive || target.Docked)) target = null;
            if (Direct)
            {
                Vector2 axis = CombatInput.Axis;
                float speed = axis.y * MoveSpeed;
                if (Air) { throttle = Mathf.Clamp(throttle + axis.y * dt * .4f, .35f, 1); speed = throttle * MoveSpeed; }
                transform.Rotate(0, axis.x * stats.turnSpeed * dt, 0);
                Advance(transform.forward * speed * dt);
                if (visual && Air) visual.localRotation = Quaternion.Slerp(visual.localRotation, Quaternion.Euler(0, 0, -axis.x * 25), dt * 6);
                if (CombatInput.Fire && !game.PointerOnUI) Fire(target);
                return;
            }
            if (visual && Air) visual.localRotation = Quaternion.Slerp(visual.localRotation, Quaternion.identity, dt * 4);
            if (enemy && !islandGuard && (order == UnitOrder.Idle || order == UnitOrder.Defending))
            {
                var found = game.NearestEnemy(this, 155);
                if (found) { target = found; order = UnitOrder.Attacking; }
            }
            Vector3 goal = destination;
            bool moving = false;
            switch (order)
            {
                case UnitOrder.Assault:
                    var contact=game.NearestEnemy(this,stats.range);
                    if(contact)Fire(contact);else moving=true;
                    break;
                case UnitOrder.Moving:
                case UnitOrder.Returning: moving = true; break;
                case UnitOrder.Patrol:
                    moving = true;
                    if (FlatDistance(transform.position, goal) < 6) { var end = destination; destination = patrolOrigin; patrolOrigin = end; goal = destination; }
                    break;
                case UnitOrder.Following:
                    if (follow && follow.Alive) { goal = follow.transform.TransformPoint(followOffset); moving = true; }
                    else order = UnitOrder.Defending;
                    break;
                case UnitOrder.Attacking:
                    if (!target) { order = UnitOrder.Defending; break; }
                    goal = target.transform.position;
                    moving = FlatDistance(transform.position, goal) > stats.range * .8f;
                    Fire(target);
                    break;
                case UnitOrder.Defending:
                    moving = FlatDistance(transform.position, goal) > 8;
                    var threat = game.NearestEnemy(this, stats.range);
                    if (threat) Fire(threat);
                    break;
            }
            if (moving)
            {
                float distance = FlatDistance(transform.position, goal);
                if (distance > 2)
                {
                    Vector3 delta = (game.campaignMode && !Air ? game.SteerAroundLand(this,goal) : goal) - transform.position; delta.y = 0;
                    var rotation = Quaternion.LookRotation(delta);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, rotation, stats.turnSpeed * dt);
                    float alignment = Mathf.Clamp01(Vector3.Dot(transform.forward, delta.normalized));
                    float speed = Mathf.Min(MoveSpeed * Mathf.Max(.15f, alignment), distance / Mathf.Max(dt, .001f));
                    Advance(transform.forward * speed * dt);
                }
                else if (order == UnitOrder.Moving || order == UnitOrder.Assault) order = UnitOrder.Idle;
            }
            if (order == UnitOrder.Idle || order == UnitOrder.Moving || order == UnitOrder.Following)
            { var threat = game.NearestEnemy(this, stats.range); if (threat) Fire(threat); }
        }

        void Advance(Vector3 delta)
        {
            Vector3 p = transform.position + delta;
            // Local separation operates only within the same movement layer.
            foreach (var other in game.units)
            {
                if (other == this || !other.Alive || other.Docked || other.Air != Air) continue;
                Vector3 away = p - other.transform.position; away.y = 0;
                float distance = away.magnitude, limit = stats.radius + other.stats.radius;
                if (distance < limit)
                {
                    if (distance < .01f) away = transform.right;
                    p += away.normalized * (limit - distance) * .5f;
                }
            }
            if(game.campaignMode&&!Air)p=game.ClearLand(p,stats.radius);
            p.x = Mathf.Clamp(p.x, -game.MapLimit, game.MapLimit); p.z = Mathf.Clamp(p.z, -game.MapLimit, game.MapLimit); p.y = Altitude;
            transform.position = p;
        }
        public void Fire(CombatUnit victim)
        {
            if (!victim || !victim.Alive || victim.Docked || victim.enemy == enemy || shotTimer > 0 || FlatDistance(transform.position, victim.transform.position) > stats.range) return;
            shotTimer = stats.cooldown;
            game.Beam(this, victim);
            victim.health = Mathf.Max(0, victim.health - stats.damage); victim.hitFlash = .4f;
            if (!victim.Alive) game.DestroyUnit(victim);
        }
        public static float FlatDistance(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }
    }
}
