using Woorf.Engine.Events;

namespace Woorf.Engine.DataModel;

public sealed partial class Player
{
    private Model? character;
    /// <summary>Fires with the new character after the property changes.</summary>
    public ScriptSignal CharacterAdded { get; } = new();
    /// <summary>Fires with the previous character before replacement or removal.</summary>
    public ScriptSignal CharacterRemoving { get; } = new();

    /// <summary>Measures world distance to the character pivot, returning zero without a character.</summary>
    /// <param name="point">World position in studs.</param>
    /// <returns>Distance in studs, or zero if the character is absent.</returns>
    public double DistanceFromCharacter(Datatypes.Vector3 point) =>
        character is null ? 0 : (character.GetPivot().Position - point).Magnitude;

    /// <summary>Current character model, or null between spawns.</summary>
    public Model? Character
    {
        get => character;
        internal set
        {
            if (character == value) return;
            if (character is not null) CharacterRemoving.Fire(character);
            character = value;
            FirePropertyChanged("Character");
            if (character is not null) CharacterAdded.Fire(character);
        }
    }
}
