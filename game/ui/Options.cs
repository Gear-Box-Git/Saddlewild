using System;
using System.Collections.Generic;
using Godot;

namespace Saddlewild.Game.Ui;

/// <summary>The player's comfort choices, kept in user://options.cfg. Every value is a number; switches are 0 or 1.</summary>
public sealed class Options
{
    const string Path = "user://options.cfg";
    public static readonly IReadOnlyDictionary<string, float> Usual = new Dictionary<string, float>
    { ["volume"] = .8f, ["music"] = 1, ["effects"] = 1, ["look"] = 1, ["stick"] = 1, ["text"] = 1, ["invert"] = 0, ["sticks"] = 0, ["calm"] = 0, ["captions"] = 0, ["full"] = 0, ["vsync"] = 1 };
    readonly ConfigFile _file = new(); readonly bool _keep;
    public event Action<string, float>? Changed;
    /// <param name="keep">False for pictures and tests: nothing is read or written.</param>
    public Options(bool keep = true) { _keep = keep; if (keep) _file.Load(Path); }
    public float Get(string key) { var v = _file.GetValue("options", key, Usual[key]); return v.VariantType is Variant.Type.Float or Variant.Type.Int ? v.AsSingle() : Usual[key]; }
    public bool On(string key) => Get(key) > .5f;
    public void Set(string key, float v) { _file.SetValue("options", key, v); if (_keep) _file.Save(Path); Changed?.Invoke(key, v); }
    public string Words(string key) => _file.GetValue("online", key, "").AsString();
    public void SetWords(string key, string v) { _file.SetValue("online", key, v); if (_keep) _file.Save(Path); }
    /// <summary>Sends every choice out once, at the start.</summary>
    public void Announce() { foreach (string k in Usual.Keys) Changed?.Invoke(k, Get(k)); }
}
