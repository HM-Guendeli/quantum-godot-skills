namespace SkillsArena;

using System;
using System.Collections.Generic;
using Godot;
using Quantum.Addons.Skills;

/// <summary>
/// The base of the scripts of an effect. Each is a child <see cref="Node"/> of the node it acts on, its
/// <see cref="Target"/>, and stands for a component of a Unity object: it starts anew whenever its target becomes
/// visible or enters the tree again, from a pool, and does nothing while the target is hidden. Main thread.
/// </summary>
public abstract partial class VfxBehaviour : Node {
  /// <summary>The effects of <see cref="Spawn"/>, for reuse. <see cref="ViewContext"/> clears it with the level.</summary>
  public static readonly ViewObjectPool<Node3D> Pool = new();

  bool _isShown;

  protected Node3D Target { get; private set; }

  public override void _Ready() {
    Target = GetParent<Node3D>();
  }

  public override void _EnterTree() {
    _isShown = false;
  }

  public override void _Process(double delta) {
    if (!Target.IsVisibleInTree()) {
      _isShown = false;
      return;
    }
    if (!_isShown) {
      // Not in _Ready(): the view of an entity gets its position after it entered the tree.
      _isShown = true;
      OnShow();
    }
    OnUpdate((float)delta);
  }

  /// <summary>The target became visible.</summary>
  protected virtual void OnShow() { }

  /// <summary>Called in each frame that the target is visible.</summary>
  protected virtual void OnUpdate(float deltaTime) { }

  /// <summary>Calls <paramref name="handler"/> when the effect <paramref name="root"/> is despawned with a delay.</summary>
  protected static void OnDespawn(Node root, Action<float> handler) {
    if (root is SkillViewObjectNode skill) {
      skill.Deinitialized += (_, delay) => handler(delay);
    } else if (root is AuraViewObjectNode aura) {
      aura.Deinitialized += (_, delay) => handler(delay);
    }
  }

  /// <summary>The descendants of <paramref name="node"/> of a type, and the node itself.</summary>
  public static IEnumerable<T> Find<T>(Node node) where T : class {
    if (node is T match) {
      yield return match;
    }
    for (int i = 0, count = node.GetChildCount(); i < count; ++i) {
      foreach (var found in Find<T>(node.GetChild(i))) {
        yield return found;
      }
    }
  }

  /// <summary>Unity's <c>Quaternion.LookRotation</c>: z points along <paramref name="direction"/>.</summary>
  public static Basis LookRotation(Vector3 direction) {
    var z = direction.Normalized();
    var x = Vector3.Up.Cross(z);
    x = x.LengthSquared() > 1e-8f ? x.Normalized() : Vector3.Right;
    return new Basis(x, z.Cross(x), z);
  }

  /// <summary>Adds an effect that ends itself (<see cref="VfxDestroyAfter"/>) to the level.</summary>
  public static void Spawn(PackedScene scene, Node parent, Vector3 position, Quaternion rotation) {
    Pool.Get(scene, new Godot.Transform3D(new Basis(rotation), position), parent);
  }
}
