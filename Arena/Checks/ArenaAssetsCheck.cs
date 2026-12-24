namespace SkillsArena;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Quantum;

/// <summary>
/// Checks the assets that <c>tools/unity2godot</c> converted, as Godot loads them. Every property in each file under
/// <c>Arena/</c> must be held by the loaded object with the same value (the codec keeps a value it does not accept aside,
/// where the simulation never sees it), and every asset reference must lead to an indexed asset.
/// <code>godot --headless --path . res://Arena/Checks/ArenaAssetsCheck.tscn</code>
/// The exit code is 0 when everything passed.
/// </summary>
public partial class ArenaAssetsCheck : Node {
  /// <summary>Default assets of Unity's SDK that ArenaSimulationConfig names and the sample does not contain or use.</summary>
  static readonly long[] UnityDefaults = {
    1713390687409538185,   // CharacterController2DConfig
    4145072864842604907,   // CharacterController3DConfig
    1909438816738453884,   // NavMeshAgentConfig
  };

  int _errors;

  public override void _Ready() {
    var index = ResourceLoader.Load<QuantumAssetIndex>("res://QuantumUser/QuantumAssetIndex.tres");
    var indexed = index.AssetGuids.Concat(index.ViewGuids).ToHashSet();   // a prototype's View component refers to its view
    var assets = 0;
    var properties = 0;
    for (var i = 0; i < index.AssetGuids.Length; ++i) {
      if (!index.AssetPaths[i].StartsWith("Arena/", StringComparison.Ordinal)) {
        continue;
      }
      var file = index.AssetFiles[i];
      var asset = ResourceLoader.Load<QuantumAsset>(file);
      if (asset?.Object == null) {
        Error(file, "does not load");
        continue;
      }
      ++assets;
      if (asset.Object.Guid.Value != index.AssetGuids[i]) {
        Error(file, "has another GUID than the index");
      }
      properties += CheckValues(file, asset.Object);
      CheckReferences(file, asset.Object, indexed);
    }
    GD.Print($"ArenaAssetsCheck: {assets} assets, {properties} properties, {_errors} errors");
    GetTree().Quit(_errors == 0 && assets > 0 ? 0 : 1);
  }

  int CheckValues(string file, AssetObject asset) {
    var config = new ConfigFile();   // reads the [resource] section: names and values as Godot parses them
    var text = FileAccess.GetFileAsString(file);
    text = text[text.IndexOf("[resource]", StringComparison.Ordinal)..];
    var script = text.IndexOf("script = ", StringComparison.Ordinal);   // a reference to the file's own header, not a value
    text = text.Remove(script, text.IndexOf('\n', script) - script);
    if (config.Parse(text) != Godot.Error.Ok) {
      Error(file, "cannot be parsed");
      return 0;
    }
    var count = 0;
    foreach (var name in config.GetSectionKeys("resource")) {
      if (name is "AssetType" or "Guid") {
        continue;
      }
      ++count;
      var written = config.GetValue("resource", name);
      if (!AssetPropertyCodec.TryGet(asset, name, out var held)) {
        Error(file, $"{name} is not a property of {asset.GetType().FullName}");
      } else if (GD.VarToStr(held) != GD.VarToStr(written)) {
        Error(file, $"{name} is {GD.VarToStr(held)} instead of {GD.VarToStr(written)}");
      }
    }
    return count;
  }

  void CheckReferences(string file, AssetObject asset, HashSet<long> indexed) {
    var properties = new Godot.Collections.Array<Godot.Collections.Dictionary>();
    AssetPropertyCodec.AppendProperties(asset, "", properties);
    foreach (var property in properties) {
      if (!property["hint_string"].AsString().Contains(AssetPropertyCodec.AssetRefHintPrefix, StringComparison.Ordinal)) {
        continue;
      }
      var name = property["name"].AsString();
      AssetPropertyCodec.TryGet(asset, name, out var value);
      foreach (var guid in value.VariantType == Variant.Type.Int ? new[] { value.AsInt64() } : value.AsInt64Array()) {
        if (guid != 0 && !indexed.Contains(guid) && !UnityDefaults.Contains(guid)) {
          Error(file, $"{name} refers to {guid.ToString(CultureInfo.InvariantCulture)}, which is not indexed");
        }
      }
    }
  }

  void Error(string file, string message) {
    ++_errors;
    GD.PrintErr($"ArenaAssetsCheck: {file}: {message}");
  }
}
