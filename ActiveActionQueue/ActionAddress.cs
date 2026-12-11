namespace ActiveActionQueue;

public static class ActionAddress
{
    public static string Join(string skillId, string entityId)
    {
        if (string.IsNullOrEmpty(skillId))
            return entityId;
        return skillId + ">" + entityId;
    }

    public static (string SkillId, string EntityId) Split(string address)
    {
        var at = address.IndexOf('>');
        if (at < 0)
            return ("", address);
        return (address[..at], address[(at + 1)..]);
    }
}

public static class ActionTarget
{
    public readonly record struct Candidate(string SkillId, string EntityId);

    public static Candidate? First(IReadOnlyList<Candidate> candidates, string address)
    {
        var wanted = ActionAddress.Split(address);
        foreach (var candidate in candidates)
        {
            if (candidate.EntityId != wanted.EntityId)
                continue;
            if (wanted.SkillId.Length > 0 && candidate.SkillId != wanted.SkillId)
                continue;
            return candidate;
        }

        return null;
    }
}
