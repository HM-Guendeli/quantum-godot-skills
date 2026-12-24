#if TOOLS
namespace Quantum.Addons.Skills.Editor
{
    using System.Collections.Generic;
    using System.Linq;
    using Godot;
    using Photon.Deterministic;
    using Quantum.Editor;
    using Quantum.Prototypes;

    /// <summary>
    /// Draws the hit radius of a skill projectile prototype in the 3D editor, on the parent of its <see cref="QuantumEntityPrototype"/> node.
    /// It handles the same nodes as the gizmo of the entity physics, which asks for the gizmos again when a prototype node is added.
    /// </summary>
    [Tool]
    public partial class SkillProjectileGizmoPlugin : EditorNode3DGizmoPlugin
    {
        private const string MATERIAL = "quantum_skill_projectile";

        private readonly Dictionary<ulong, long> _drawnRadii = new Dictionary<ulong, long>();

        public SkillProjectileGizmoPlugin()
        {
            CreateMaterial(MATERIAL, EntityPrototypeGizmoPlugin.ColliderColor);
        }

        public override string _GetGizmoName() => "Quantum Skill Projectile";

        public override bool _HasGizmo(Node3D node) => EntityPrototypeGizmoPlugin.Prototype(node) != null;

        public override void _Redraw(EditorNode3DGizmo gizmo)
        {
            Node3D node = gizmo.GetNode3D();
            FP     radius = GetRadius(node);

            gizmo.Clear();
            _drawnRadii[node.GetInstanceId()] = radius.RawValue;

            if (radius > 0)
            {
                List<Vector3> lines = GetLines(radius);
                gizmo.AddLines(lines.ToArray(), GetMaterial(MATERIAL, gizmo));
            }
        }

        /// <summary>
        /// Draws the gizmos again whose radius has changed. Component lists do not report changes to their nodes.
        /// </summary>
        public void Refresh()
        {
            foreach ((ulong id, long drawnRadius) in _drawnRadii.ToArray())
            {
                if (GodotObject.InstanceFromId(id) is not Node3D node)
                {
                    _drawnRadii.Remove(id);
                }
                else if (node.IsInsideTree() && GetRadius(node).RawValue != drawnRadius)
                {
                    node.UpdateGizmos();
                }
            }
        }

        /// <summary>Radius of the projectile prototype of an entity node, 0 if it has none.</summary>
        internal static FP GetRadius(Node3D node)
        {
            QuantumComponentList components = EntityPrototypeGizmoPlugin.Prototype(node)?.Components;
            return components?.Components?.OfType<SkillProjectilePrototype>().FirstOrDefault()?.Radius ?? 0;
        }

        /// <summary>Line segments of a sphere with a radius.</summary>
        internal static List<Vector3> GetLines(FP radius)
        {
            List<Vector3> lines = new List<Vector3>();
            ShapeOutline3D.Append(new Shape3DConfig { ShapeType = Shape3DType.Sphere, SphereRadius = radius }, lines);
            return lines;
        }
    }
}
#endif
