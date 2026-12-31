// Física de caixas e esferas alinhadas aos eixos. Aproximação: ignora rotação.
using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public class Collider : Component
    { public bool isTrigger;
        internal override void Kill() { dead = true; Physics.colliders.Remove(this); }
        internal virtual Vector3 Half { get { var s = transform.lossyScale; return new Vector3(Math.Abs(s.x), Math.Abs(s.y), Math.Abs(s.z)) * 0.5f; } }
    }
    public class BoxCollider : Collider { }
    public class SphereCollider : Collider { }
    public struct Ray { public Vector3 origin, direction; public Ray(Vector3 o, Vector3 d) { origin = o; direction = d.normalized; } public Vector3 GetPoint(float d) => origin + direction * d; }
    public struct RaycastHit { public Vector3 point, normal; public Collider collider; }

    public static class Physics
    {
        internal static readonly List<Collider> colliders = new List<Collider>();

        public static bool Raycast(Ray r, out RaycastHit hit, float max) => Raycast(r.origin, r.direction, out hit, max);

        // Como no Unity, não enxerga o colisor em que o raio já começa dentro.
        public static bool Raycast(Vector3 origin, Vector3 direction, out RaycastHit hit, float max)
        {
            hit = default;
            var d = direction.normalized;
            float best = max;
            bool found = false;
            foreach (var c in colliders)
            {
                if (!c.gameObject.Active) continue;
                var p = c.transform.position;
                var h = c.Half;
                float enter = float.NegativeInfinity, exit = float.PositiveInfinity;
                Vector3 normal = default;
                if (!Slab(origin.x, d.x, p.x, h.x, Vector3.right, ref enter, ref exit, ref normal)) continue;
                if (!Slab(origin.y, d.y, p.y, h.y, Vector3.up, ref enter, ref exit, ref normal)) continue;
                if (!Slab(origin.z, d.z, p.z, h.z, Vector3.forward, ref enter, ref exit, ref normal)) continue;
                if (enter < 0 || enter > exit || enter > best) continue;
                best = enter;
                found = true;
                hit = new RaycastHit { point = origin + d * enter, normal = normal, collider = c };
            }
            return found;
        }

        static bool Slab(float o, float d, float center, float half, Vector3 axis, ref float enter, ref float exit, ref Vector3 normal)
        {
            if (Math.Abs(d) < 1e-7f) return Math.Abs(o - center) <= half;
            float a = (center - half - o) / d, b = (center + half - o) / d;
            if (a > b) (a, b) = (b, a);
            if (a > enter) { enter = a; normal = axis * (d > 0 ? -1 : 1); }
            if (b < exit) exit = b;
            return true;
        }
    }

    public enum CollisionFlags { None = 0, Sides = 1, Above = 2, Below = 4 }

    public class CharacterController : Collider
    {
        public float height = 2, radius = 0.5f;
        public bool enabled = true, isGrounded;
        public Vector3 velocity;
        internal override Vector3 Half => new Vector3(radius, height / 2, radius);

        readonly List<(Vector3 min, Vector3 max)> near = new List<(Vector3, Vector3)>();

        public CollisionFlags Move(Vector3 motion)
        {
            var start = transform.position;
            var pos = start;
            var half = Half;
            float reach = motion.magnitude + 3;
            near.Clear();
            foreach (var c in Physics.colliders)
            {
                if (c == this || !c.gameObject.Active) continue;
                var p = c.transform.position; var h = c.Half;
                if (Math.Abs(p.x - pos.x) > h.x + reach || Math.Abs(p.y - pos.y) > h.y + reach || Math.Abs(p.z - pos.z) > h.z + reach) continue;
                near.Add((p - h, p + h));
            }
            var flags = CollisionFlags.None;
            int steps = Math.Max(1, (int)Math.Ceiling(motion.magnitude / 0.2f));
            var step = motion / steps;
            for (int i = 0; i < steps; i++)
            {
                if (Blocked(pos, new Vector3(step.x, 0, 0), half)) flags |= CollisionFlags.Sides; else pos.x += step.x;
                if (Blocked(pos, new Vector3(0, 0, step.z), half)) flags |= CollisionFlags.Sides; else pos.z += step.z;
                if (Blocked(pos, new Vector3(0, step.y, 0), half)) flags |= step.y < 0 ? CollisionFlags.Below : CollisionFlags.Above;
                else pos.y += step.y;
            }
            transform.position = pos;
            isGrounded = (flags & CollisionFlags.Below) != 0;
            velocity = Time.deltaTime > 0 ? (pos - start) / Time.deltaTime : Vector3.zero;
            return flags;
        }

        // Só bloqueia o que passaria a sobrepor: quem já está dentro consegue sair.
        bool Blocked(Vector3 pos, Vector3 delta, Vector3 half)
        {
            if (delta.sqrMagnitude == 0) return false;
            var next = pos + delta;
            foreach (var (min, max) in near)
                if (Overlap(next, half, min, max) && !Overlap(pos, half, min, max)) return true;
            return false;
        }

        static bool Overlap(Vector3 p, Vector3 h, Vector3 min, Vector3 max) =>
            p.x + h.x > min.x + 0.001f && p.x - h.x < max.x - 0.001f && p.y + h.y > min.y + 0.001f && p.y - h.y < max.y - 0.001f &&
            p.z + h.z > min.z + 0.001f && p.z - h.z < max.z - 0.001f;
    }
}
