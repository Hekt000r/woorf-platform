using Woorf.Engine.DataModel;
using Woorf.Engine.Datatypes;

namespace Woorf.Engine.Scripting;

internal sealed partial class BackendBindings
{
    private bool TryReadLegacy(nint state, Instance instance, string property) => instance switch
    {
        Sound sound => TryReadSound(state, sound, property),
        Trail trail => TryReadTrail(state, trail, property),
        Beam beam when beam.HasBeamProperty(property) => Push(state, beam.GetBeamProperty(property)) == 1,
        Attachment attachment => TryReadAttachment(state, attachment, property),
        BodyVelocity body => TryReadBodyVelocity(state, body, property),
        Explosion explosion => TryReadExplosion(state, explosion, property),
        RigidJoint joint => TryReadJoint(state, joint, property),
        ParticleEmitter emitter => TryReadParticleEmitter(state, emitter, property),
        _ => false,
    };

    private bool TryWriteLegacy(nint state, Instance instance, string property) => instance switch
    {
        Sound sound => TryWriteSound(state, sound, property),
        Trail trail => TryWriteTrail(state, trail, property),
        Beam beam when beam.HasBeamProperty(property) => WriteBeam(state, beam, property),
        Attachment attachment => TryWriteAttachment(state, attachment, property),
        BodyVelocity body => TryWriteBodyVelocity(state, body, property),
        Explosion explosion => TryWriteExplosion(state, explosion, property),
        RigidJoint joint => TryWriteJoint(state, joint, property),
        ParticleEmitter emitter => TryWriteParticleEmitter(state, emitter, property),
        _ => false,
    };

    private bool WriteBeam(nint state, Beam beam, string property)
    {
        object? value = property switch
        {
            "Attachment0" or "Attachment1" => ReadAttachment(state, 3),
            "Enabled" or "FaceCamera" => ReadBoolean(state, 3),
            "Texture" => Text(state, 3),
            "Color" => ReadSequence(state, 3, 2),
            "Transparency" => ReadSequence(state, 3, 3),
            _ => Number(state, 3),
        };
        if (value is double number && !double.IsFinite(number)) throw new ArgumentException("Expected finite Beam value.");
        beam.SetBeamProperty(property, value);
        return true;
    }

    private bool TryReadSound(nint state, Sound sound, string property)
    {
        switch (property)
        {
            case "SoundId": Push(state, sound.SoundId); break;
            case "Volume": Push(state, sound.Volume); break;
            case "PlaybackSpeed": Push(state, sound.PlaybackSpeed); break;
            case "Looped": Push(state, sound.Looped); break;
            case "PlayOnRemove": Push(state, sound.PlayOnRemove); break;
            case "Playing": Push(state, sound.Playing); break;
            case "TimeLength": Push(state, sound.TimeLength); break;
            case "TimePosition": Push(state, sound.TimePosition); break;
            case "Ended": signals.PushSignal(state, sound.Ended); break;
            default: return false;
        }
        return true;
    }

    private bool TryWriteSound(nint state, Sound sound, string property)
    {
        switch (property)
        {
            case "SoundId": sound.SoundId = Text(state, 3); break;
            case "Volume": sound.Volume = Number(state, 3); break;
            case "PlaybackSpeed": sound.PlaybackSpeed = Number(state, 3); break;
            case "Looped": sound.Looped = ReadBoolean(state, 3); break;
            case "PlayOnRemove": sound.PlayOnRemove = ReadBoolean(state, 3); break;
            default: return false;
        }
        return true;
    }

    private bool TryReadTrail(nint state, Trail trail, string property)
    {
        switch (property)
        {
            case "Enabled": Push(state, trail.Enabled); break;
            case "FaceCamera": Push(state, trail.FaceCamera); break;
            case "Attachment0": Push(state, trail.Attachment0); break;
            case "Attachment1": Push(state, trail.Attachment1); break;
            case "Color": Push(state, trail.Color); break;
            case "Transparency": Push(state, trail.Transparency); break;
            case "Lifetime": Push(state, trail.Lifetime); break;
            default: return false;
        }
        return true;
    }

    private bool TryWriteTrail(nint state, Trail trail, string property)
    {
        switch (property)
        {
            case "Enabled": trail.Enabled = ReadBoolean(state, 3); break;
            case "FaceCamera": trail.FaceCamera = ReadBoolean(state, 3); break;
            case "Attachment0": trail.Attachment0 = ReadAttachment(state, 3); break;
            case "Attachment1": trail.Attachment1 = ReadAttachment(state, 3); break;
            case "Color": trail.Color = ReadSequence(state, 3, 2); break;
            case "Transparency": trail.Transparency = ReadSequence(state, 3, 3); break;
            case "Lifetime": trail.Lifetime = Number(state, 3); break;
            default: return false;
        }
        return true;
    }

    private bool TryReadAttachment(nint state, Attachment attachment, string property)
    {
        switch (property)
        {
            case "CFrame": Push(state, attachment.CFrame); break;
            case "Position": Push(state, attachment.Position); break;
            case "Visible": Push(state, attachment.Visible); break;
            default: return false;
        }
        return true;
    }

    private bool TryWriteAttachment(nint state, Attachment attachment, string property)
    {
        switch (property)
        {
            case "CFrame": attachment.CFrame = ReadFrame(state, 3); break;
            case "Position": attachment.Position = ReadVector(state, 3); break;
            case "Visible": attachment.Visible = ReadBoolean(state, 3); break;
            default: return false;
        }
        return true;
    }

    private bool TryReadBodyVelocity(nint state, BodyVelocity body, string property)
    {
        switch (property)
        {
            case "Velocity" or "velocity": Push(state, body.Velocity); break;
            case "MaxForce" or "maxForce": Push(state, body.MaxForce); break;
            case "P": Push(state, body.P); break;
            default: return false;
        }
        return true;
    }

    private bool TryWriteBodyVelocity(nint state, BodyVelocity body, string property)
    {
        switch (property)
        {
            case "Velocity" or "velocity": body.Velocity = ReadVector(state, 3); break;
            case "MaxForce" or "maxForce": body.MaxForce = ReadVector(state, 3); break;
            case "P": body.P = Number(state, 3); break;
            default: return false;
        }
        return true;
    }

    private bool TryReadExplosion(nint state, Explosion explosion, string property)
    {
        switch (property)
        {
            case "Position": Push(state, explosion.Position); break;
            case "BlastRadius": Push(state, explosion.BlastRadius); break;
            case "BlastPressure": Push(state, explosion.BlastPressure); break;
            case "DestroyJointRadiusPercent": Push(state, explosion.DestroyJointRadiusPercent); break;
            case "Visible": Push(state, explosion.Visible); break;
            case "Hit": signals.PushSignal(state, explosion.Hit); break;
            default: return false;
        }
        return true;
    }

    private bool TryWriteExplosion(nint state, Explosion explosion, string property)
    {
        switch (property)
        {
            case "Position": explosion.Position = ReadVector(state, 3); break;
            case "BlastRadius": explosion.BlastRadius = Number(state, 3); break;
            case "BlastPressure": explosion.BlastPressure = Number(state, 3); break;
            case "DestroyJointRadiusPercent": explosion.DestroyJointRadiusPercent = Number(state, 3); break;
            case "Visible": explosion.Visible = ReadBoolean(state, 3); break;
            default: return false;
        }
        return true;
    }

    private bool TryReadParticleEmitter(nint state, ParticleEmitter emitter, string property)
    {
        switch (property)
        {
            case "Enabled": Push(state, emitter.Enabled); break;
            case "Rate": Push(state, emitter.Rate); break;
            case "Speed": Push(state, emitter.Speed); break;
            case "Color": Push(state, emitter.Color); break;
            case "Transparency": Push(state, emitter.Transparency); break;
            case "Size": Push(state, emitter.Size); break;
            default: return false;
        }
        return true;
    }

    private bool TryWriteParticleEmitter(nint state, ParticleEmitter emitter, string property)
    {
        switch (property)
        {
            case "Enabled": emitter.Enabled = ReadBoolean(state, 3); break;
            case "Rate": emitter.Rate = Number(state, 3); break;
            case "Speed":
                emitter.Speed = Read(state, 3) is NumberRange range ? range : throw new ArgumentException("Expected NumberRange.");
                break;
            case "Color": emitter.Color = ReadSequence(state, 3, 2); break;
            case "Transparency": emitter.Transparency = ReadSequence(state, 3, 3); break;
            case "Size": emitter.Size = ReadSequence(state, 3, 3); break;
            default: return false;
        }
        return true;
    }

    private bool TryReadJoint(nint state, RigidJoint joint, string property)
    {
        switch (property)
        {
            case "Active": Push(state, joint.Active); break;
            case "Enabled": Push(state, joint.Enabled); break;
            case nameof(RigidJoint.Part0): Push(state, joint.Part0); break;
            case nameof(RigidJoint.Part1): Push(state, joint.Part1); break;
            case nameof(RigidJoint.C0): Push(state, joint.C0); break;
            case nameof(RigidJoint.C1): Push(state, joint.C1); break;
            default: return false;
        }
        return true;
    }

    private bool TryWriteJoint(nint state, RigidJoint joint, string property)
    {
        switch (property)
        {
            case "Enabled": joint.Enabled = ReadBoolean(state, 3); break;
            case nameof(RigidJoint.Part0): joint.Part0 = ReadJointPart(state); break;
            case nameof(RigidJoint.Part1): joint.Part1 = ReadJointPart(state); break;
            case nameof(RigidJoint.C0): joint.C0 = ReadFrame(state, 3); break;
            case nameof(RigidJoint.C1): joint.C1 = ReadFrame(state, 3); break;
            default: return false;
        }
        return true;
    }

    internal HashSet<BasePart>? ReadJointCandidates(nint state) => Read(state, 2) switch
    {
        null => null,
        LuaTableValue table => table.Entries.Select(entry => entry.Value as BasePart
            ?? throw new ArgumentException("Expected an array of parts.")).ToHashSet(),
        _ => throw new ArgumentException("Expected an array of parts."),
    };

    private BasePart? ReadJointPart(nint state) => Read(state, 3) switch
    {
        null => null,
        BasePart part => part,
        _ => throw new ArgumentException("Expected BasePart or nil."),
    };

    private bool ReadBoolean(nint state, int index) =>
        Read(state, index) is bool value ? value : throw new ArgumentException("Expected boolean.");

    private Vector3 ReadVector(nint state, int index) =>
        Read(state, index) is Vector3 value ? value : throw new ArgumentException("Expected Vector3.");

    private CFrame ReadFrame(nint state, int index) =>
        Read(state, index) is CFrame value ? value : throw new ArgumentException("Expected CFrame.");

    private Attachment? ReadAttachment(nint state, int index) => Read(state, index) switch
    {
        null => null,
        Attachment attachment => attachment,
        _ => throw new ArgumentException("Expected Attachment or nil."),
    };

    private SequenceValue ReadSequence(nint state, int index, int kind) =>
        Read(state, index) is SequenceValue value && value.Kind == kind
            ? value : throw new ArgumentException("Expected sequence.");
}
