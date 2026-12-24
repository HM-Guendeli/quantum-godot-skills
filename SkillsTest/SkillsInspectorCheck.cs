namespace Quantum.SkillsTest {
#if TOOLS
  using System;
  using System.Collections.Generic;
  using System.Linq;
  using System.Threading.Tasks;
  using Quantum.Addons.Skills;
  using Quantum.Addons.Skills.Editor;
#endif
  using Godot;

  /// <summary>
  /// Checks the inspector and the gizmo of the Quantum Skills plugin inside the editor, then quits with exit code 0 or 1:
  /// <c>godot --headless --editor --path . res://SkillsTest/SkillsInspectorCheck.tscn -- --skills-inspector-check</c>.
  /// Without the argument (the scene opened by hand) it does nothing. It edits assets in memory and saves none. In a
  /// window, <c>--shots=&lt;folder&gt;</c> saves pictures. Close other editors of the project first.
  /// </summary>
  [Tool]
  public partial class SkillsInspectorCheck : Node {
#if TOOLS
    const string Skill = "res://Arena/Examples/01-Basics/01.01-Slash/Slash-Skill.tres";
    const string Dart = "res://Arena/Examples/04-Projectiles/04.03-VenomDart/VenomDart.tscn";

    /// <summary>Kept after the check opens another scene, which frees the node.</summary>
    static int s_errors;
    static string s_shots;
    static SceneTree s_tree;
    static EditorInspector Inspector => EditorInterface.Singleton.GetInspector();

    public override void _Ready() {
      var arguments = OS.GetCmdlineUserArgs();
      if (!Engine.IsEditorHint() || !arguments.Contains("--skills-inspector-check")) {
        return;
      }
      s_shots = arguments.FirstOrDefault(a => a.StartsWith("--shots="))?.Substring("--shots=".Length);
      s_errors = 0;
      s_tree = GetTree();
      foreach (var split in EditorInterface.Singleton.GetBaseControl().FindChildren("*", "DockSplitContainer", true, false).OfType<SplitContainer>().Where(c => !c.Vertical && s_shots != null)) {
        split.SplitOffsets = split.SplitOffsets.SkipLast(1).Append(split.SplitOffsets[^1] - 320).ToArray();  // a wider inspector for the pictures
      }
      _ = RunAndQuit();
    }

    static async Task RunAndQuit() {
      try {
        while (EditorInterface.Singleton.GetResourceFilesystem().IsScanning()) {
          await Frames(5);
        }
        await Frames(30);
        await CheckSkill();
        await CheckAssets();
        await CheckGizmo();
      } catch (Exception e) {
        Check(false, $"no exception: {e}");
      }
      GD.Print($"SkillsInspectorCheck: {s_errors} errors");
      s_tree.Quit(s_errors == 0 ? 0 : 1);
    }

    static async Task CheckSkill() {
      var skill = GD.Load<QuantumAsset>(Skill);
      var before = Values(skill);
      await Edit(skill);
      // Godot keeps the arrays folded until they are opened once.
      Inspector.ExpandAllFolding();
      await Frames(10);
      Check(Same(before, Values(skill)), "showing a skill changes nothing");
      await Shot("skill");

      Check(!Row("TickInterval").Visible && !Row("InitialTickOffset").Visible, "the tick fields are hidden");
      await Toggle("TickInterval", true);
      Check(Row("TickInterval").Visible && Row("InitialTickOffset").Visible, "the ticking toggle shows them");
      Check(skill.Get("TickInterval").AsInt64() == 0, "and sets the interval to 0");
      await Undo();
      Check(!Row("TickInterval").Visible && Same(before, Values(skill)), "undo hides them and restores the interval");

      Check(Rows<EditorProperty>().Any(r => r.Label == "Use Global Cooldown (0.5s)"), "the global cooldown shows its duration");
      var group = Row("Group").FindChildren("*", nameof(OptionButton), true, false).OfType<OptionButton>().FirstOrDefault();
      Check(group?.Text == "Primary" && group.GetItemText(0) != "None", $"the group is a menu of names: {group?.Text}");
      Check(Row("ViewObjects/0/DestroyDelay").ReadOnly && Row("ViewObjects/0/CancelTime").ReadOnly == !((SkillConfig)skill.Object).ViewObjects[0].SupportsCancelTime,
        "fields of a view object without their condition are read-only");
      await Set(skill, "ViewObjects/0/AutoDespawn", true);
      Check(!Row("ViewObjects/0/DestroyDelay").ReadOnly, "and editable with it");
      await Undo();
      Check(Row("ViewObjects/0/DestroyDelay").ReadOnly, "until undo");

      var question = Row("Cooldown").FindChildren("*", nameof(Button), true, false).OfType<Button>().First(b => b.Text == "?");
      Check(question.GetGlobalRect().Position.X >= Row("Cooldown").FindChildren("*", nameof(LineEdit), true, false).OfType<LineEdit>().First().GetGlobalRect().End.X, "the ? is next to the value");
      Check(question.TooltipText.StartsWith("Time in seconds before the skill can be activated again."), $"the tooltip is the summary: {question.TooltipText}");
      question.EmitSignal(BaseButton.SignalName.Pressed);
      await Frames(3);
      Check(Rows<SkillTooltipBox>().Count(b => b.Visible) == 1, "the ? opens one box");
      question.EmitSignal(BaseButton.SignalName.Pressed);

      var header = Header(0, "Actions");
      GD.Print($"       header: '{header.Text}', symbols: '{header.Symbols}'");
      Check(header.Text.Contains("70") && !Row("Actions/0/Phase").IsVisibleInTree(), $"a module is closed under its description: {header.Text}");
      await Press(header);
      Check(Row("Actions/0/Phase").IsVisibleInTree(), "a click opens it");
      Press(Row("Actions/0/Phase"), "?");
      await Frames(3);
      var box = Rows<SkillTooltipBox>().FirstOrDefault(b => b.Visible);
      Check(box != null && box.Text.Contains("Trigger") && !box.Text.Contains("[cell"), "the phase tooltip has a table");
      await ScrollTo(Header(0, "Actions"));
      await ScrollTo(Row("Actions/0/Target/Angle"));
      await Shot("module");
      Press(Row("Actions/0/Phase"), "?");

      var picker = (SkillModuleProperty)Row("Actions/0/__type");
      var menu = picker.CreateMenu();
      var names = Enumerable.Range(0, menu.ItemCount).Select(menu.GetItemText).ToArray();
      var apply = Array.IndexOf(names, "Apply Effect");
      Check(names[0] == "None" && names.Contains("Spawn Entity") && apply > 0, $"the menu has {names.Length} names");
      var submenu = menu.GetItemSubmenuNode(apply);
      var items = Enumerable.Range(0, submenu.ItemCount).Select(submenu.GetItemText).ToList();
      Check(submenu.IsItemChecked(items.IndexOf("Damage")) && items.Contains("Heal"), $"Apply Effect has a submenu of {items.Count} effects");

      picker.Pick(submenu.GetItemId(items.IndexOf("Heal")));
      await Frames(10);
      Check(((ApplyEffectAction)((SkillConfig)skill.Object).Actions[0]).Effect?.GetType().Name == "HealEffect"
        && skill.Get("Actions/0/Target/Angle").AsInt64() == 7864320, "picking an effect keeps the action's target");
      Check(Row("Actions/0/Phase").IsVisibleInTree(), "and the module stays open");
      await Undo();
      Check(Same(before, Values(skill)), "undo restores the effect with its values");

      picker = (SkillModuleProperty)Row("Actions/0/__type");
      menu = picker.CreateMenu();
      picker.Pick(menu.GetItemId(Array.IndexOf(names, "Spawn Entity")));
      await Frames(10);
      Check(((SkillConfig)skill.Object).Actions[0] is SpawnEntityAction && Header(0, "Actions").Symbols.Contains('⚠'), $"a new module warns about its empty fields: {Header(0, "Actions").Symbols}");
      await Undo();
      Check(Same(before, Values(skill)), "undo restores the module with its values");

      await Set(skill, "Actions/count", 2);
      Check(Header(1, "Actions").Text.Contains("Missing") && Row("Actions/1/__type").IsVisibleInTree() && !Row("Actions/0/__type").IsVisibleInTree(),
        "a module that is added opens, and the other one closes");
      await ScrollTo(Row("Actions/1/__type"));
      await Shot("added");
      await Undo();
      Check(Same(before, Values(skill)), "undo removes it");
    }

    static async Task CheckAssets() {
      var files = Files("res://Arena").Concat(Files("res://SkillsTest")).ToList();
      var assets = 0;
      var modules = 0;
      var unnamed = new List<string>();
      var changed = new List<string>();
      var overrides = false;
      var components = false;
      foreach (var file in files) {
        if (GD.Load(file) is not QuantumAsset asset || asset.Object is not (SkillConfig or AuraConfig or SkillZoneConfig or SkillProjectileConfig)) {
          continue;
        }
        var before = Values(asset);
        await Edit(asset, 4);
        ++assets;
        if (!Same(before, Values(asset))) {
          changed.Add(file);
        }
        foreach (var header in Rows<SkillModuleHeader>()) {
          ++modules;
          if (header.Text.Contains("Missing") || header.Symbols.Contains('⚠') || header.Text.Contains('[')) {
            unnamed.Add($"{file}: {header.Text} {header.Symbols}");
          }
        }
        components |= Rows<EditorProperty>().Any(r => r.GetEditedProperty().ToString().EndsWith("Component/RawValue")
          && r.FindChildren("*", nameof(OptionButton), true, false).OfType<OptionButton>().Any(o => o.Text.Length > 0 && !o.Text.Contains(':')));
        if (!overrides && Rows<EditorProperty>().FirstOrDefault(r => r.GetEditedProperty().ToString().EndsWith("Overrides/Duration")) is { } row) {
          overrides = true;
          var path = row.GetEditedProperty().ToString().Replace("Duration", "OverrideDuration");
          var isOn = asset.Get(path).AsBool();
          Check(row.ReadOnly == !isOn && Rows<EditorProperty>().All(r => r.GetEditedProperty() != path), "a value without its override is read-only, and the toggle has no row");
          await Set(asset, path, !isOn);
          Check(Rows<EditorProperty>().First(r => r.GetEditedProperty() == row.GetEditedProperty()).ReadOnly == isOn, "the override toggle changes that");
          if (s_shots != null) {
            Inspector.ExpandAllFolding();
            await Frames(10);
            await Press(Rows<SkillModuleHeader>().First(h => path.StartsWith(h.Path.Replace("__type", ""))));
            await ScrollTo(Rows<EditorProperty>().First(r => r.GetEditedProperty().ToString().EndsWith("Overrides/Stacks")));
          }
          await Shot("overrides");
          await Undo();
        }
      }
      Check(components, "component types are a menu of names");
      Check(assets > 40 && modules > 40, $"{assets} assets shown, with {modules} modules");
      Check(changed.Count == 0, $"no asset changed: {string.Join(", ", changed)}");
      Check(unnamed.Count == 0, $"every module has a description and no warning: {string.Join("; ", unnamed)}");
      Check(overrides, "aura overrides found");
    }

    static async Task CheckGizmo() {
      EditorInterface.Singleton.OpenSceneFromPath(Dart);
      EditorInterface.Singleton.SetMainScreenEditor("3D");
      await Frames(20);
      var root = (Node3D)EditorInterface.Singleton.GetEditedSceneRoot();
      Check(root?.Name == "VenomDart", "the projectile scene is open");
      Check(SkillProjectileGizmoPlugin.GetRadius(root).RawValue == 16384, "its radius is 0.25");
      Check(SkillProjectileGizmoPlugin.GetLines(Photon.Deterministic.FP._0_25).All(p => Mathf.Abs(p.Length() - 0.25f) < 0.001f), "the outline is a sphere of that radius");
      EditorNode3DGizmo gizmo = root.GetGizmos().OfType<EditorNode3DGizmo>().FirstOrDefault(g => g.GetPlugin() is SkillProjectileGizmoPlugin);
      Check(gizmo != null || DisplayServer.GetName() == "headless", "the node has the gizmo");

      var components = Quantum.Editor.EntityPrototypeGizmoPlugin.Prototype(root).Components;
      await Edit(components);
      var row = Rows<EditorProperty>().FirstOrDefault(r => r.GetEditedProperty() == "Components/0/Radius");
      Check(row != null && row.FindChildren("*", nameof(Button), true, false).OfType<Button>().Any(b => b.Text == "?"), "component fields have tooltips");
      EditorInterface.Singleton.GetSelection().AddNode(root);
      await Frames(5);
      await Shot("gizmo");
    }

    static IEnumerable<string> Files(string folder) {
      return DirAccess.GetFilesAt(folder).Where(f => f.EndsWith(".tres")).Select(f => $"{folder}/{f}")
        .Concat(DirAccess.GetDirectoriesAt(folder).SelectMany(d => Files($"{folder}/{d}")));
    }

    static async Task Edit(Resource resource, int frames = 15) {
      EditorInterface.Singleton.EditResource(resource);
      await Frames(frames);
    }

    /// <summary>Sets a property as the inspector does, with undo.</summary>
    static async Task Set(GodotObject edited, string property, Variant value) {
      var undo = EditorInterface.Singleton.GetEditorUndoRedo();
      undo.CreateAction($"Set {property}", UndoRedo.MergeMode.Disable, edited);
      undo.AddDoProperty(edited, property, value);
      undo.AddUndoProperty(edited, property, edited.Get(property));
      undo.CommitAction();
      await Frames(10);
    }

    /// <summary>Undo through the editor's shortcut, so that the editor reports it.</summary>
    static async Task Undo() {
      EditorInterface.Singleton.GetBaseControl().GetViewport().GuiReleaseFocus();
      var mac = OS.GetName() == "macOS";
      foreach (var pressed in new[] { true, false }) {
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.Z, PhysicalKeycode = Key.Z, MetaPressed = mac, CtrlPressed = !mac, Pressed = pressed });
      }
      await Frames(12);
    }

    static async Task Toggle(string controlField, bool isOn) {
      var row = Rows<SkillFieldsToggleProperty>().First(r => r.GetEditedProperty() == controlField);
      row.FindChildren("*", nameof(CheckBox), true, false).OfType<CheckBox>().First().ButtonPressed = isOn;
      await Frames(10);
    }

    static async Task Press(SkillModuleHeader header) {
      header.GetChild<Button>(0).EmitSignal(BaseButton.SignalName.Pressed);
      await Frames(5);
    }

    static void Press(EditorProperty row, string button) {
      row.FindChildren("*", nameof(Button), true, false).OfType<Button>().First(b => b.Text == button).EmitSignal(BaseButton.SignalName.Pressed);
    }

    static async Task ScrollTo(Control control) {
      await Frames(3);
      if (GodotObject.IsInstanceValid(control)) {
        Inspector.EnsureControlVisible(control);
      }
      await Frames(5);
    }

    static IEnumerable<T> Rows<T>() where T : Control => Descendants(Inspector).OfType<T>().Where(r => !r.IsQueuedForDeletion());

    static IEnumerable<Node> Descendants(Node node) => node.GetChildren().SelectMany(c => Descendants(c).Prepend(c));

    static EditorProperty Row(string property) => Rows<EditorProperty>().First(r => r.GetEditedProperty() == property && r is not SkillFieldsToggleProperty);

    static SkillModuleHeader Header(int index, string array) => Rows<SkillModuleHeader>().First(h => h.Path == $"{array}/{index}/__type");

    static Dictionary<string, Variant> Values(GodotObject edited) => edited.GetPropertyList()
      .Where(p => (p["usage"].AsInt64() & (long)PropertyUsageFlags.Storage) != 0)
      .Select(p => p["name"].AsString()).Distinct().ToDictionary(n => n, n => edited.Get(n));

    static bool Same(Dictionary<string, Variant> a, Dictionary<string, Variant> b) {
      var differences = a.Keys.Union(b.Keys).Where(k => !a.TryGetValue(k, out var x) || !b.TryGetValue(k, out var y) || GD.VarToStr(x) != GD.VarToStr(y)).ToList();
      if (differences.Count > 0) {
        GD.Print($"       differences: {string.Join(", ", differences.Take(6))}");
      }
      return differences.Count == 0;
    }

    static async Task Frames(int count) {
      for (var i = 0; i < count; ++i) {
        await s_tree.ToSignal(s_tree, SceneTree.SignalName.ProcessFrame);
      }
    }

    static async Task Shot(string name) {
      if (s_shots == null) {
        return;
      }
      await s_tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
      EditorInterface.Singleton.GetBaseControl().GetViewport().GetTexture().GetImage().SavePng($"{s_shots}/{name}.png");
    }

    static void Check(bool ok, string what) {
      GD.Print($"{(ok ? "ok    " : "FAILED")} {what}");
      s_errors += ok ? 0 : 1;
    }
#endif
  }
}
