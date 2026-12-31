using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A way to reach the lights of a keyboard: the software of its maker, or Windows. Everything here runs on the thread of KeyboardDriver, never on the one of the game.
/// A link never keeps the lights: if the game stops, the maker or Windows takes them back by itself after a few seconds at most.
/// </summary>
public abstract class KeyboardLink
{
    /// <summary>
    /// Who gives the lights, for the logs.
    /// </summary>
    public abstract string Name { get; }

    /// <summary>
    /// Where the lights are. Known once Find has answered.
    /// </summary>
    public KeyboardLayout Layout { get; protected set; }

    /// <summary>
    /// Shortest time between two pictures, in seconds.
    /// </summary>
    public virtual float Period => 0.05f;

    /// <summary>
    /// Tells if there is a keyboard with a color for each key, and if it can be reached. The lights must not change.
    /// </summary>
    /// <param name="devices">Maker and model of each input device of the computer.</param>
    public abstract bool Find(ISet<(int maker, int model)> devices);

    /// <summary>
    /// Takes the lights.
    /// </summary>
    public abstract bool Open();

    /// <summary>
    /// Shows a picture, with one color for each light of the layout.
    /// </summary>
    public abstract void Show(Color32[] colors);

    /// <summary>
    /// Called about once per second while the lights are taken.
    /// </summary>
    public virtual void KeepAlive() { }

    /// <summary>
    /// Gives the lights back. It can be called at any time, even if they were not taken.
    /// </summary>
    public abstract void Close();

    /// <summary>
    /// Tells if one of the devices is in a list of models of a maker.
    /// </summary>
    protected static bool Has(ISet<(int maker, int model)> devices, int maker, int[] models)
    {
        foreach (int model in models)
        {
            if (devices.Contains((maker, model))) return true;
        }
        return false;
    }
}
