using System.IO;

public enum MoveKind : byte { Deploy, Equip, Support, Discard, Battle, Attack, EndTurn, Drop }

// One thing a player did in an online match. Both computers play the same match, so only these are sent.
// Cards are named by their place in the hand, and champions by their slot. -1 stands for none.
public struct Move {
    public MoveKind Kind;
    public int Hand;
    // The slot of the player's champion that attacks, or the slot a card was put in.
    public int Slot;
    // The champion it is about. For attacks that is an enemy, and none means the player.
    public int Target;
    public bool TargetIsEnemy;
    // Which of the cards to choose from was picked.
    public int Choice;
    // The table before the move, to notice when the two computers don't agree.
    public int Checksum;

    public Move(MoveKind kind) {
        Kind = kind;
        Hand = Slot = Target = Choice = -1;
        TargetIsEnemy = false;
        Checksum = 0;
    }

    public void Write(BinaryWriter writer) {
        writer.Write((byte)Kind);
        foreach (int number in new[] { Hand, Slot, Target, Choice }) writer.Write((sbyte)number);
        writer.Write(TargetIsEnemy);
        writer.Write(Checksum);
    }

    public static Move Read(BinaryReader reader) => new Move((MoveKind)reader.ReadByte()) {
        Hand = reader.ReadSByte(), Slot = reader.ReadSByte(), Target = reader.ReadSByte(), Choice = reader.ReadSByte(),
        TargetIsEnemy = reader.ReadBoolean(), Checksum = reader.ReadInt32()
    };
}
