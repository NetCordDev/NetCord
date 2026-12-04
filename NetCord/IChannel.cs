using NetCord.JsonModels;
using NetCord.Rest;

namespace NetCord;

public partial interface IChannel : IEntity, ISpanFormattable
{
    public ChannelType Type { get; }

    public ChannelFlags? Flags { get; }

    public static IChannel Create(JsonChannel jsonModel, RestClient client)
    {
        return jsonModel.Type switch
        {
            ChannelType.TextGuildChannel => new TextGuildChannel(jsonModel, jsonModel.GuildId.GetValueOrDefault(), client),
            ChannelType.DMChannel => new DMChannel(jsonModel, client),
            ChannelType.VoiceGuildChannel => new VoiceGuildChannel(jsonModel, jsonModel.GuildId.GetValueOrDefault(), client),
            ChannelType.GroupDMChannel => new GroupDMChannel(jsonModel, client),
            ChannelType.CategoryGuildChannel => new CategoryGuildChannel(jsonModel, jsonModel.GuildId.GetValueOrDefault(), client),
            ChannelType.AnnouncementGuildChannel => new AnnouncementGuildChannel(jsonModel, jsonModel.GuildId.GetValueOrDefault(), client),
            ChannelType.AnnouncementGuildThread => new AnnouncementGuildThread(jsonModel, client),
            ChannelType.PublicGuildThread => new PublicGuildThread(jsonModel, client),
            ChannelType.PrivateGuildThread => new PrivateGuildThread(jsonModel, client),
            ChannelType.StageGuildChannel => new StageGuildChannel(jsonModel, jsonModel.GuildId.GetValueOrDefault(), client),
            ChannelType.DirectoryGuildChannel => new DirectoryGuildChannel(jsonModel, jsonModel.GuildId.GetValueOrDefault(), client),
            ChannelType.ForumGuildChannel => new ForumGuildChannel(jsonModel, jsonModel.GuildId.GetValueOrDefault(), client),
            ChannelType.MediaGuildChannel => new MediaGuildChannel(jsonModel, jsonModel.GuildId.GetValueOrDefault(), client),
            ChannelType.ApplicationGuildChannel => new ApplicationGuildChannel(jsonModel, jsonModel.GuildId.GetValueOrDefault(), client),
            _ => new UnknownChannel(jsonModel, client),
        };
    }
}

public partial class UnknownChannel(JsonChannel jsonModel, RestClient client) : ClientEntity(jsonModel, client), IChannel
{
    public ChannelType Type { get; } = jsonModel.Type;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;
}

public partial interface IMessageableChannel : IChannel;

public partial interface IMessageChannel : IMessageableChannel
{
    public ulong? LastMessageId { get; }

    public DateTimeOffset? LastPinAt { get; }

    public static new IMessageChannel Create(JsonChannel jsonModel, RestClient client)
    {
        return jsonModel.Type switch
        {
            ChannelType.TextGuildChannel => new TextGuildChannel(jsonModel, jsonModel.GuildId.GetValueOrDefault(), client),
            ChannelType.DMChannel => new DMChannel(jsonModel, client),
            ChannelType.VoiceGuildChannel => new VoiceGuildChannel(jsonModel, jsonModel.GuildId.GetValueOrDefault(), client),
            ChannelType.GroupDMChannel => new GroupDMChannel(jsonModel, client),
            ChannelType.AnnouncementGuildChannel => new AnnouncementGuildChannel(jsonModel, jsonModel.GuildId.GetValueOrDefault(), client),
            ChannelType.AnnouncementGuildThread => new AnnouncementGuildThread(jsonModel, client),
            ChannelType.PublicGuildThread => new PublicGuildThread(jsonModel, client),
            ChannelType.PrivateGuildThread => new PrivateGuildThread(jsonModel, client),
            ChannelType.StageGuildChannel => new StageGuildChannel(jsonModel, jsonModel.GuildId.GetValueOrDefault(), client),
            ChannelType.ApplicationGuildChannel => new ApplicationGuildChannel(jsonModel, jsonModel.GuildId.GetValueOrDefault(), client),
            _ => new UnknownMessageChannel(jsonModel, client),
        };
    }
}

public partial class UnknownMessageChannel(JsonChannel jsonModel, RestClient client) : ClientEntity(jsonModel, client), IMessageChannel
{
    public ChannelType Type { get; } = jsonModel.Type;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;

    public ulong? LastMessageId { get; } = jsonModel.LastMessageId;

    public DateTimeOffset? LastPinAt { get; } = jsonModel.LastPinAt;
}

public partial interface INamedChannel : IChannel
{
    public string Name { get; }
}

public partial interface IPrivateChannel : IMessageChannel
{
    public IReadOnlyDictionary<ulong, User> Recipients { get; }
}

public sealed partial class DMChannel(JsonChannel jsonModel, RestClient client) : ClientEntity(jsonModel, client), IPrivateChannel
{
    public ChannelType Type => ChannelType.DMChannel;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;

    public ulong? LastMessageId { get; } = jsonModel.LastMessageId;

    public DateTimeOffset? LastPinAt { get; } = jsonModel.LastPinAt;

    public IReadOnlyDictionary<ulong, User> Recipients { get; } = jsonModel.Recipients!.ToDictionary(r => r.Id, r => new User(r, client));

    public override string ToString() => $"<#{Id}>";

    public override bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) => Mention.TryFormatChannel(destination, out charsWritten, Id);
}

public sealed partial class GroupDMChannel(JsonChannel jsonModel, RestClient client) : ClientEntity(jsonModel, client), IPrivateChannel
{
    public ChannelType Type => ChannelType.GroupDMChannel;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;

    public ulong? LastMessageId { get; } = jsonModel.LastMessageId;

    public DateTimeOffset? LastPinAt { get; } = jsonModel.LastPinAt;

    public ulong? OwnerId { get; } = jsonModel.OwnerId;

    public ulong? ApplicationId { get; } = jsonModel.ApplicationId;

    public bool Managed { get; } = jsonModel.Managed.GetValueOrDefault();

    public IReadOnlyDictionary<ulong, User> Recipients { get; } = jsonModel.Recipients!.ToDictionary(r => r.Id, r => new User(r, client));

    public string? Name { get; } = jsonModel.Name;

    public string? IconHash { get; } = jsonModel.IconHash;

    public override string ToString() => $"<#{Id}>";

    public override bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) => Mention.TryFormatChannel(destination, out charsWritten, Id);
}

public partial interface IGuildBasedChannel : IChannel
{
    public ulong GuildId { get; }
}

public partial interface IMaybeObfuscatedGuildChannel : IGuildBasedChannel
{
    public int Position { get; }

    public ulong? ParentId { get; }

    public static IMaybeObfuscatedGuildChannel Create(JsonChannel jsonModel, ulong guildId, RestClient client)
    {
        if (jsonModel.Flags is not { } flags || !flags.HasFlag(ChannelFlags.ChannelObfuscated))
            return IGuildChannel.Create(jsonModel, guildId, client);

        return jsonModel.Type switch
        {
            ChannelType.TextGuildChannel => new ObfuscatedTextGuildChannel(jsonModel, guildId, client),
            ChannelType.VoiceGuildChannel => new ObfuscatedVoiceGuildChannel(jsonModel, guildId, client),
            ChannelType.CategoryGuildChannel => new ObfuscatedCategoryGuildChannel(jsonModel, guildId, client),
            ChannelType.AnnouncementGuildChannel => new ObfuscatedAnnouncementGuildChannel(jsonModel, guildId, client),
            ChannelType.StageGuildChannel => new ObfuscatedStageGuildChannel(jsonModel, guildId, client),
            ChannelType.DirectoryGuildChannel => new ObfuscatedDirectoryGuildChannel(jsonModel, guildId, client),
            ChannelType.ForumGuildChannel => new ObfuscatedForumGuildChannel(jsonModel, guildId, client),
            ChannelType.MediaGuildChannel => new ObfuscatedMediaGuildChannel(jsonModel, guildId, client),
            ChannelType.ApplicationGuildChannel => new ObfuscatedApplicationGuildChannel(jsonModel, guildId, client),
            _ => new ObfuscatedUnknownGuildChannel(jsonModel, guildId, client),
        };
    }
}

public partial interface IGuildChannel : IMaybeObfuscatedGuildChannel
{
    public string Name { get; }

    public IReadOnlyDictionary<ulong, PermissionOverwrite> PermissionOverwrites { get; }

    public Permissions? Permissions { get; }

    public Permissions? AppPermissions { get; }

    public static new IGuildChannel Create(JsonChannel jsonModel, ulong guildId, RestClient client)
    {
        return jsonModel.Type switch
        {
            ChannelType.TextGuildChannel => new TextGuildChannel(jsonModel, guildId, client),
            ChannelType.VoiceGuildChannel => new VoiceGuildChannel(jsonModel, guildId, client),
            ChannelType.CategoryGuildChannel => new CategoryGuildChannel(jsonModel, guildId, client),
            ChannelType.AnnouncementGuildChannel => new AnnouncementGuildChannel(jsonModel, guildId, client),
            ChannelType.StageGuildChannel => new StageGuildChannel(jsonModel, guildId, client),
            ChannelType.DirectoryGuildChannel => new DirectoryGuildChannel(jsonModel, guildId, client),
            ChannelType.ForumGuildChannel => new ForumGuildChannel(jsonModel, guildId, client),
            ChannelType.MediaGuildChannel => new MediaGuildChannel(jsonModel, guildId, client),
            ChannelType.ApplicationGuildChannel => new ApplicationGuildChannel(jsonModel, guildId, client),
            _ => new UnknownGuildChannel(jsonModel, guildId, client),
        };
    }
}

public partial interface IObfuscatedGuildChannel : IMaybeObfuscatedGuildChannel;

public partial class UnknownGuildChannel(JsonChannel jsonModel, ulong guildId, RestClient client) : ClientEntity(jsonModel, client), IGuildChannel
{
    public ChannelType Type { get; } = jsonModel.Type;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;

    public int Position { get; } = jsonModel.Position.GetValueOrDefault();

    public ulong? ParentId { get; } = jsonModel.ParentId;

    public ulong GuildId { get; } = guildId;

    public string Name { get; } = jsonModel.Name!;

    public Permissions? Permissions { get; } = jsonModel.Permissions;

    public Permissions? AppPermissions { get; } = jsonModel.AppPermissions;

    public IReadOnlyDictionary<ulong, PermissionOverwrite> PermissionOverwrites { get; } = jsonModel.PermissionOverwrites is { } permissionOverwrites
        ? permissionOverwrites.ToDictionary(p => p.Id, p => new PermissionOverwrite(p))
        : [];

    public override string ToString() => $"<#{Id}>";

    public override bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) => Mention.TryFormatChannel(destination, out charsWritten, Id);
}

public partial class ObfuscatedUnknownGuildChannel(JsonChannel jsonModel, ulong guildId, RestClient client) : ClientEntity(jsonModel, client), IObfuscatedGuildChannel
{
    public ChannelType Type { get; } = jsonModel.Type;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;

    public int Position { get; } = jsonModel.Position.GetValueOrDefault();

    public ulong? ParentId { get; } = jsonModel.ParentId;

    public ulong GuildId { get; } = guildId;

    public override string ToString() => $"<#{Id}>";

    public override bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) => Mention.TryFormatChannel(destination, out charsWritten, Id);
}

public partial interface IMaybeObfuscatedTextGuildChannel : IMaybeObfuscatedGuildChannel, IMessageableChannel;

public sealed partial class TextGuildChannel(JsonChannel jsonModel, ulong guildId, RestClient client) : ClientEntity(jsonModel, client), IMaybeObfuscatedTextGuildChannel, IGuildChannel, IMessageChannel
{
    public ChannelType Type => ChannelType.TextGuildChannel;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;

    public int Position { get; } = jsonModel.Position.GetValueOrDefault();

    public ulong? ParentId { get; } = jsonModel.ParentId;

    public ulong GuildId { get; } = guildId;

    public string Name { get; } = jsonModel.Name!;

    public Permissions? Permissions { get; } = jsonModel.Permissions;

    public Permissions? AppPermissions { get; } = jsonModel.AppPermissions;

    public IReadOnlyDictionary<ulong, PermissionOverwrite> PermissionOverwrites { get; } = jsonModel.PermissionOverwrites is { } permissionOverwrites
        ? permissionOverwrites.ToDictionary(p => p.Id, p => new PermissionOverwrite(p))
        : [];

    public ulong? LastMessageId { get; } = jsonModel.LastMessageId;

    public DateTimeOffset? LastPinAt { get; } = jsonModel.LastPinAt;

    public string? Topic { get; } = jsonModel.Topic;

    public int? SlowmodeSeconds { get; } = jsonModel.SlowmodeSeconds;

    public bool Nsfw { get; } = jsonModel.Nsfw.GetValueOrDefault();

    public ThreadArchiveDuration DefaultAutoArchiveDuration { get; } = jsonModel.DefaultAutoArchiveDuration.GetValueOrDefault();

    public int? DefaultThreadSlowmodeSeconds { get; } = jsonModel.DefaultThreadSlowmodeSeconds;

    public override string ToString() => $"<#{Id}>";

    public override bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) => Mention.TryFormatChannel(destination, out charsWritten, Id);
}

public sealed partial class ObfuscatedTextGuildChannel(JsonChannel jsonModel, ulong guildId, RestClient client) : ClientEntity(jsonModel, client), IMaybeObfuscatedTextGuildChannel, IObfuscatedGuildChannel
{
    public ChannelType Type => ChannelType.TextGuildChannel;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;

    public int Position { get; } = jsonModel.Position.GetValueOrDefault();

    public ulong? ParentId { get; } = jsonModel.ParentId;

    public ulong GuildId { get; } = guildId;

    public override string ToString() => $"<#{Id}>";

    public override bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) => Mention.TryFormatChannel(destination, out charsWritten, Id);
}

public partial interface IMaybeObfuscatedVoiceBasedGuildChannel : IMaybeObfuscatedGuildChannel, IMessageableChannel;

public partial interface IVoiceBasedGuildChannel : IMaybeObfuscatedVoiceBasedGuildChannel, IGuildChannel, IMessageChannel
{
    public int Bitrate { get; }

    public int UserLimit { get; }

    public string? RtcRegion { get; }

    public VideoQualityMode VideoQualityMode { get; }
}

public partial interface IObfuscatedVoiceBasedGuildChannel : IMaybeObfuscatedVoiceBasedGuildChannel, IObfuscatedGuildChannel;

public partial interface IMaybeObfuscatedVoiceGuildChannel : IMaybeObfuscatedVoiceBasedGuildChannel, IMessageableChannel;

public sealed partial class VoiceGuildChannel(JsonChannel jsonModel, ulong guildId, RestClient client) : ClientEntity(jsonModel, client), IMaybeObfuscatedVoiceGuildChannel, IVoiceBasedGuildChannel, IMessageChannel
{
    public ChannelType Type => ChannelType.VoiceGuildChannel;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;

    public int Position { get; } = jsonModel.Position.GetValueOrDefault();

    public ulong? ParentId { get; } = jsonModel.ParentId;

    public ulong GuildId { get; } = guildId;

    public string Name { get; } = jsonModel.Name!;

    public Permissions? Permissions { get; } = jsonModel.Permissions;

    public Permissions? AppPermissions { get; } = jsonModel.AppPermissions;

    public IReadOnlyDictionary<ulong, PermissionOverwrite> PermissionOverwrites { get; } = jsonModel.PermissionOverwrites is { } permissionOverwrites
        ? permissionOverwrites.ToDictionary(p => p.Id, p => new PermissionOverwrite(p))
        : [];

    public int Bitrate { get; } = jsonModel.Bitrate.GetValueOrDefault();

    public int UserLimit { get; } = jsonModel.UserLimit.GetValueOrDefault();

    public string? RtcRegion { get; } = jsonModel.RtcRegion;

    public VideoQualityMode VideoQualityMode { get; } = jsonModel.VideoQualityMode.GetValueOrDefault(VideoQualityMode.Auto);

    public ulong? LastMessageId { get; } = jsonModel.LastMessageId;

    public DateTimeOffset? LastPinAt { get; } = jsonModel.LastPinAt;

    public int? SlowmodeSeconds { get; } = jsonModel.SlowmodeSeconds;

    public bool Nsfw { get; } = jsonModel.Nsfw.GetValueOrDefault();

    public override string ToString() => $"<#{Id}>";

    public override bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) => Mention.TryFormatChannel(destination, out charsWritten, Id);
}

public sealed partial class ObfuscatedVoiceGuildChannel(JsonChannel jsonModel, ulong guildId, RestClient client) : ClientEntity(jsonModel, client), IMaybeObfuscatedVoiceGuildChannel, IObfuscatedVoiceBasedGuildChannel
{
    public ChannelType Type => ChannelType.VoiceGuildChannel;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;

    public int Position { get; } = jsonModel.Position.GetValueOrDefault();

    public ulong? ParentId { get; } = jsonModel.ParentId;

    public ulong GuildId { get; } = guildId;

    public override string ToString() => $"<#{Id}>";

    public override bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) => Mention.TryFormatChannel(destination, out charsWritten, Id);
}

public partial interface IMaybeObfuscatedCategoryGuildChannel : IMaybeObfuscatedGuildChannel;

public sealed partial class CategoryGuildChannel(JsonChannel jsonModel, ulong guildId, RestClient client) : ClientEntity(jsonModel, client), IMaybeObfuscatedCategoryGuildChannel, IGuildChannel
{
    public ChannelType Type => ChannelType.CategoryGuildChannel;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;

    public int Position { get; } = jsonModel.Position.GetValueOrDefault();

    ulong? IMaybeObfuscatedGuildChannel.ParentId => null;

    public ulong GuildId { get; } = guildId;

    public string Name { get; } = jsonModel.Name!;

    public Permissions? Permissions { get; } = jsonModel.Permissions;

    public Permissions? AppPermissions { get; } = jsonModel.AppPermissions;

    public IReadOnlyDictionary<ulong, PermissionOverwrite> PermissionOverwrites { get; } = jsonModel.PermissionOverwrites is { } permissionOverwrites
        ? permissionOverwrites.ToDictionary(p => p.Id, p => new PermissionOverwrite(p))
        : [];

    public override string ToString() => $"<#{Id}>";

    public override bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) => Mention.TryFormatChannel(destination, out charsWritten, Id);
}

public sealed partial class ObfuscatedCategoryGuildChannel(JsonChannel jsonModel, ulong guildId, RestClient client) : ClientEntity(jsonModel, client), IMaybeObfuscatedCategoryGuildChannel, IObfuscatedGuildChannel
{
    public ChannelType Type => ChannelType.CategoryGuildChannel;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;

    public int Position { get; } = jsonModel.Position.GetValueOrDefault();

    ulong? IMaybeObfuscatedGuildChannel.ParentId => null;

    public ulong GuildId { get; } = guildId;

    public override string ToString() => $"<#{Id}>";

    public override bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) => Mention.TryFormatChannel(destination, out charsWritten, Id);
}

public partial interface IMaybeObfuscatedAnnouncementGuildChannel : IMaybeObfuscatedGuildChannel, IMessageableChannel;

public sealed partial class AnnouncementGuildChannel(JsonChannel jsonModel, ulong guildId, RestClient client) : ClientEntity(jsonModel, client), IMaybeObfuscatedAnnouncementGuildChannel, IGuildChannel, IMessageChannel
{
    public ChannelType Type => ChannelType.AnnouncementGuildChannel;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;

    public int Position { get; } = jsonModel.Position.GetValueOrDefault();

    public ulong? ParentId { get; } = jsonModel.ParentId;

    public ulong GuildId { get; } = guildId;

    public string Name { get; } = jsonModel.Name!;

    public Permissions? Permissions { get; } = jsonModel.Permissions;

    public Permissions? AppPermissions { get; } = jsonModel.AppPermissions;

    public IReadOnlyDictionary<ulong, PermissionOverwrite> PermissionOverwrites { get; } = jsonModel.PermissionOverwrites is { } permissionOverwrites
        ? permissionOverwrites.ToDictionary(p => p.Id, p => new PermissionOverwrite(p))
        : [];

    public ulong? LastMessageId { get; } = jsonModel.LastMessageId;

    public DateTimeOffset? LastPinAt { get; } = jsonModel.LastPinAt;

    public string? Topic { get; } = jsonModel.Topic;

    public bool Nsfw { get; } = jsonModel.Nsfw.GetValueOrDefault();

    public ThreadArchiveDuration DefaultAutoArchiveDuration { get; } = jsonModel.DefaultAutoArchiveDuration.GetValueOrDefault();

    public override string ToString() => $"<#{Id}>";

    public override bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) => Mention.TryFormatChannel(destination, out charsWritten, Id);
}

public sealed partial class ObfuscatedAnnouncementGuildChannel(JsonChannel jsonModel, ulong guildId, RestClient client) : ClientEntity(jsonModel, client), IMaybeObfuscatedAnnouncementGuildChannel, IObfuscatedGuildChannel
{
    public ChannelType Type => ChannelType.AnnouncementGuildChannel;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;

    public int Position { get; } = jsonModel.Position.GetValueOrDefault();

    public ulong? ParentId { get; } = jsonModel.ParentId;

    public ulong GuildId { get; } = guildId;

    public override string ToString() => $"<#{Id}>";

    public override bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) => Mention.TryFormatChannel(destination, out charsWritten, Id);
}

public partial interface IGuildThread : IGuildBasedChannel, IMessageChannel, ICloneable
{
    public string Name { get; }

    public ulong ParentId { get; }

    public ulong OwnerId { get; }

    public int MessageCount { get; }

    public int UserCount { get; }

    public GuildThreadMetadata Metadata { get; }

    public ThreadCurrentUser? CurrentUser { get; set; }

    public int TotalMessageSent { get; }

    public int? SlowmodeSeconds { get; }

    public Permissions? Permissions { get; }

    public Permissions? AppPermissions { get; }

    public static new IGuildThread Create(JsonChannel jsonModel, RestClient client)
    {
        return jsonModel.Type switch
        {
            ChannelType.AnnouncementGuildThread => new AnnouncementGuildThread(jsonModel, client),
            ChannelType.PublicGuildThread => new PublicGuildThread(jsonModel, client),
            ChannelType.PrivateGuildThread => new PrivateGuildThread(jsonModel, client),
            _ => new UnknownGuildThread(jsonModel, client),
        };
    }
}

public sealed partial class UnknownGuildThread(JsonChannel jsonModel, RestClient client) : ClientEntity(jsonModel, client), IGuildThread
{
    public ChannelType Type { get; } = jsonModel.Type;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;

    public string Name { get; } = jsonModel.Name!;

    public ulong ParentId { get; } = jsonModel.ParentId.GetValueOrDefault();

    public ulong OwnerId { get; } = jsonModel.OwnerId.GetValueOrDefault();

    public int MessageCount { get; } = jsonModel.MessageCount.GetValueOrDefault();

    public int UserCount { get; } = jsonModel.UserCount.GetValueOrDefault();

    public GuildThreadMetadata Metadata { get; } = new GuildThreadMetadata(jsonModel.Metadata!);

    public ThreadCurrentUser? CurrentUser { get; set; } = jsonModel.CurrentUser is { } currentUser ? new ThreadCurrentUser(currentUser) : null;

    public int TotalMessageSent { get; } = jsonModel.TotalMessageSent.GetValueOrDefault();

    public ulong GuildId { get; } = jsonModel.GuildId.GetValueOrDefault();

    public ulong? LastMessageId { get; } = jsonModel.LastMessageId;

    public DateTimeOffset? LastPinAt { get; } = jsonModel.LastPinAt;

    public int? SlowmodeSeconds { get; } = jsonModel.SlowmodeSeconds;

    public Permissions? Permissions { get; } = jsonModel.Permissions;

    public Permissions? AppPermissions { get; } = jsonModel.AppPermissions;

    public override string ToString() => $"<#{Id}>";

    public override bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) => Mention.TryFormatChannel(destination, out charsWritten, Id);

    public object Clone() => MemberwiseClone();
}

public sealed partial class AnnouncementGuildThread(JsonChannel jsonModel, RestClient client) : ClientEntity(jsonModel, client), IGuildThread
{
    public ChannelType Type => ChannelType.AnnouncementGuildThread;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;

    public string Name { get; } = jsonModel.Name!;

    public ulong ParentId { get; } = jsonModel.ParentId.GetValueOrDefault();

    public ulong OwnerId { get; } = jsonModel.OwnerId.GetValueOrDefault();

    public int MessageCount { get; } = jsonModel.MessageCount.GetValueOrDefault();

    public int UserCount { get; } = jsonModel.UserCount.GetValueOrDefault();

    public GuildThreadMetadata Metadata { get; } = new GuildThreadMetadata(jsonModel.Metadata!);

    public ThreadCurrentUser? CurrentUser { get; set; } = jsonModel.CurrentUser is { } currentUser ? new ThreadCurrentUser(currentUser) : null;

    public int TotalMessageSent { get; } = jsonModel.TotalMessageSent.GetValueOrDefault();

    public ulong GuildId { get; } = jsonModel.GuildId.GetValueOrDefault();

    public ulong? LastMessageId { get; } = jsonModel.LastMessageId;

    public DateTimeOffset? LastPinAt { get; } = jsonModel.LastPinAt;

    public int? SlowmodeSeconds { get; } = jsonModel.SlowmodeSeconds;

    public Permissions? Permissions { get; } = jsonModel.Permissions;

    public Permissions? AppPermissions { get; } = jsonModel.AppPermissions;

    public override string ToString() => $"<#{Id}>";

    public override bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) => Mention.TryFormatChannel(destination, out charsWritten, Id);

    public object Clone() => MemberwiseClone();
}

public sealed partial class PublicGuildThread(JsonChannel jsonModel, RestClient client) : ClientEntity(jsonModel, client), IGuildThread
{
    public ChannelType Type => ChannelType.PublicGuildThread;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;

    public string Name { get; } = jsonModel.Name!;

    public ulong ParentId { get; } = jsonModel.ParentId.GetValueOrDefault();

    public ulong OwnerId { get; } = jsonModel.OwnerId.GetValueOrDefault();

    public int MessageCount { get; } = jsonModel.MessageCount.GetValueOrDefault();

    public int UserCount { get; } = jsonModel.UserCount.GetValueOrDefault();

    public GuildThreadMetadata Metadata { get; } = new(jsonModel.Metadata!);

    public ThreadCurrentUser? CurrentUser { get; set; } = jsonModel.CurrentUser is { } currentUser ? new(currentUser) : null;

    public int TotalMessageSent { get; } = jsonModel.TotalMessageSent.GetValueOrDefault();

    public ulong GuildId { get; } = jsonModel.GuildId.GetValueOrDefault();

    public ulong? LastMessageId { get; } = jsonModel.LastMessageId;

    public DateTimeOffset? LastPinAt { get; } = jsonModel.LastPinAt;

    public int? SlowmodeSeconds { get; } = jsonModel.SlowmodeSeconds;

    public Permissions? Permissions { get; } = jsonModel.Permissions;

    public Permissions? AppPermissions { get; } = jsonModel.AppPermissions;

    public IReadOnlyList<ulong>? AppliedTags { get; } = jsonModel.AppliedTags;

    public RestMessage? Message { get; } = jsonModel.Message is { } message ? new(message, client) : null;

    public override string ToString() => $"<#{Id}>";

    public override bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) => Mention.TryFormatChannel(destination, out charsWritten, Id);

    public object Clone() => MemberwiseClone();
}

public sealed partial class PrivateGuildThread(JsonChannel jsonModel, RestClient client) : ClientEntity(jsonModel, client), IGuildThread
{
    public ChannelType Type => ChannelType.PrivateGuildThread;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;

    public string Name { get; } = jsonModel.Name!;

    public ulong ParentId { get; } = jsonModel.ParentId.GetValueOrDefault();

    public ulong OwnerId { get; } = jsonModel.OwnerId.GetValueOrDefault();

    public int MessageCount { get; } = jsonModel.MessageCount.GetValueOrDefault();

    public int UserCount { get; } = jsonModel.UserCount.GetValueOrDefault();

    public GuildThreadMetadata Metadata { get; } = new(jsonModel.Metadata!);

    public ThreadCurrentUser? CurrentUser { get; set; } = jsonModel.CurrentUser is { } currentUser ? new(currentUser) : null;

    public int TotalMessageSent { get; } = jsonModel.TotalMessageSent.GetValueOrDefault();

    public ulong GuildId { get; } = jsonModel.GuildId.GetValueOrDefault();

    public ulong? LastMessageId { get; } = jsonModel.LastMessageId;

    public DateTimeOffset? LastPinAt { get; } = jsonModel.LastPinAt;

    public int? SlowmodeSeconds { get; } = jsonModel.SlowmodeSeconds;

    public Permissions? Permissions { get; } = jsonModel.Permissions;

    public Permissions? AppPermissions { get; } = jsonModel.AppPermissions;

    public override string ToString() => $"<#{Id}>";

    public override bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) => Mention.TryFormatChannel(destination, out charsWritten, Id);

    public object Clone() => MemberwiseClone();
}

public partial interface IMaybeObfuscatedStageGuildChannel : IMaybeObfuscatedVoiceBasedGuildChannel;

public sealed partial class StageGuildChannel(JsonChannel jsonModel, ulong guildId, RestClient client) : ClientEntity(jsonModel, client), IMaybeObfuscatedStageGuildChannel, IVoiceBasedGuildChannel, IMessageChannel
{
    public ChannelType Type => ChannelType.StageGuildChannel;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;

    public int Position { get; } = jsonModel.Position.GetValueOrDefault();

    public ulong? ParentId { get; } = jsonModel.ParentId;

    public ulong GuildId { get; } = guildId;

    public string Name { get; } = jsonModel.Name!;

    public Permissions? Permissions { get; } = jsonModel.Permissions;

    public Permissions? AppPermissions { get; } = jsonModel.AppPermissions;

    public IReadOnlyDictionary<ulong, PermissionOverwrite> PermissionOverwrites { get; } = jsonModel.PermissionOverwrites is { } permissionOverwrites
        ? permissionOverwrites.ToDictionary(p => p.Id, p => new PermissionOverwrite(p))
        : [];

    public int Bitrate { get; } = jsonModel.Bitrate.GetValueOrDefault();

    public int UserLimit { get; } = jsonModel.UserLimit.GetValueOrDefault();

    public string? RtcRegion { get; } = jsonModel.RtcRegion;

    public VideoQualityMode VideoQualityMode { get; } = jsonModel.VideoQualityMode.GetValueOrDefault(VideoQualityMode.Auto);

    public ulong? LastMessageId { get; } = jsonModel.LastMessageId;

    public DateTimeOffset? LastPinAt { get; } = jsonModel.LastPinAt;

    public int? SlowmodeSeconds { get; } = jsonModel.SlowmodeSeconds;

    public bool Nsfw { get; } = jsonModel.Nsfw.GetValueOrDefault();

    public override string ToString() => $"<#{Id}>";

    public override bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) => Mention.TryFormatChannel(destination, out charsWritten, Id);
}

public sealed partial class ObfuscatedStageGuildChannel(JsonChannel jsonModel, ulong guildId, RestClient client) : ClientEntity(jsonModel, client), IMaybeObfuscatedStageGuildChannel, IObfuscatedVoiceBasedGuildChannel
{
    public ChannelType Type => ChannelType.StageGuildChannel;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;

    public int Position { get; } = jsonModel.Position.GetValueOrDefault();

    public ulong? ParentId { get; } = jsonModel.ParentId;

    public ulong GuildId { get; } = guildId;

    public override string ToString() => $"<#{Id}>";

    public override bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) => Mention.TryFormatChannel(destination, out charsWritten, Id);
}

public partial interface IMaybeObfuscatedDirectoryGuildChannel : IMaybeObfuscatedGuildChannel;

public sealed partial class DirectoryGuildChannel(JsonChannel jsonModel, ulong guildId, RestClient client) : ClientEntity(jsonModel, client), IMaybeObfuscatedDirectoryGuildChannel, IGuildChannel
{
    public ChannelType Type => ChannelType.DirectoryGuildChannel;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;

    public int Position { get; } = jsonModel.Position.GetValueOrDefault();

    public ulong? ParentId { get; } = jsonModel.ParentId;

    public ulong GuildId { get; } = guildId;

    public string Name { get; } = jsonModel.Name!;

    public Permissions? Permissions { get; } = jsonModel.Permissions;

    public Permissions? AppPermissions { get; } = jsonModel.AppPermissions;

    public IReadOnlyDictionary<ulong, PermissionOverwrite> PermissionOverwrites { get; } = jsonModel.PermissionOverwrites is { } permissionOverwrites
        ? permissionOverwrites.ToDictionary(p => p.Id, p => new PermissionOverwrite(p))
        : [];

    public override string ToString() => $"<#{Id}>";

    public override bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) => Mention.TryFormatChannel(destination, out charsWritten, Id);
}

public sealed partial class ObfuscatedDirectoryGuildChannel(JsonChannel jsonModel, ulong guildId, RestClient client) : ClientEntity(jsonModel, client), IMaybeObfuscatedDirectoryGuildChannel, IObfuscatedGuildChannel
{
    public ChannelType Type => ChannelType.DirectoryGuildChannel;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;

    public int Position { get; } = jsonModel.Position.GetValueOrDefault();

    public ulong? ParentId { get; } = jsonModel.ParentId;

    public ulong GuildId { get; } = guildId;

    public override string ToString() => $"<#{Id}>";

    public override bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) => Mention.TryFormatChannel(destination, out charsWritten, Id);
}

public partial interface IMaybeObfuscatedThreadOnlyGuildChannel : IMaybeObfuscatedGuildChannel;

public partial interface IThreadOnlyGuildChannel : IMaybeObfuscatedThreadOnlyGuildChannel, IGuildChannel
{
    public bool Nsfw { get; }

    public string? Topic { get; }

    public ulong? LastMessageId { get; }

    public DateTimeOffset? LastPinAt { get; }

    public int? SlowmodeSeconds { get; }

    public ThreadArchiveDuration? DefaultAutoArchiveDuration { get; }

    public IReadOnlyList<ForumTag>? AvailableTags { get; }

    public ForumGuildChannelDefaultReaction? DefaultReactionEmoji { get; }

    public int? DefaultThreadSlowmodeSeconds { get; }

    public SortOrderType? DefaultSortOrder { get; }

    public ForumLayoutType? DefaultForumLayout { get; }
}

public partial interface IObfuscatedThreadOnlyGuildChannel : IMaybeObfuscatedThreadOnlyGuildChannel, IObfuscatedGuildChannel;

public partial interface IMaybeObfuscatedForumGuildChannel : IMaybeObfuscatedThreadOnlyGuildChannel;

public sealed partial class ForumGuildChannel(JsonChannel jsonModel, ulong guildId, RestClient client) : ClientEntity(jsonModel, client), IMaybeObfuscatedForumGuildChannel, IThreadOnlyGuildChannel
{
    public ChannelType Type => ChannelType.ForumGuildChannel;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;

    public int Position { get; } = jsonModel.Position.GetValueOrDefault();

    public ulong? ParentId { get; } = jsonModel.ParentId;

    public ulong GuildId { get; } = guildId;

    public string Name { get; } = jsonModel.Name!;

    public Permissions? Permissions { get; } = jsonModel.Permissions;

    public Permissions? AppPermissions { get; } = jsonModel.AppPermissions;

    public IReadOnlyDictionary<ulong, PermissionOverwrite> PermissionOverwrites { get; } = jsonModel.PermissionOverwrites is { } permissionOverwrites
        ? permissionOverwrites.ToDictionary(p => p.Id, p => new PermissionOverwrite(p))
        : [];

    public bool Nsfw { get; } = jsonModel.Nsfw.GetValueOrDefault();

    public string? Topic { get; } = jsonModel.Topic;

    public ulong? LastMessageId { get; } = jsonModel.LastMessageId;

    public DateTimeOffset? LastPinAt { get; } = jsonModel.LastPinAt;

    public int? SlowmodeSeconds { get; } = jsonModel.SlowmodeSeconds;

    public ThreadArchiveDuration? DefaultAutoArchiveDuration { get; } = jsonModel.DefaultAutoArchiveDuration;

    public IReadOnlyList<ForumTag>? AvailableTags { get; } = [.. jsonModel.AvailableTags!.Select(t => new ForumTag(t))];

    public ForumGuildChannelDefaultReaction? DefaultReactionEmoji { get; } = jsonModel.DefaultReactionEmoji is { } defaultReactionEmoji ? new ForumGuildChannelDefaultReaction(defaultReactionEmoji) : null;

    public int? DefaultThreadSlowmodeSeconds { get; } = jsonModel.DefaultThreadSlowmodeSeconds;

    public SortOrderType? DefaultSortOrder { get; } = jsonModel.DefaultSortOrder;

    public ForumLayoutType? DefaultForumLayout { get; } = jsonModel.DefaultForumLayout;

    public override string ToString() => $"<#{Id}>";

    public override bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) => Mention.TryFormatChannel(destination, out charsWritten, Id);
}

public sealed partial class ObfuscatedForumGuildChannel(JsonChannel jsonModel, ulong guildId, RestClient client) : ClientEntity(jsonModel, client), IMaybeObfuscatedForumGuildChannel, IObfuscatedThreadOnlyGuildChannel
{
    public ChannelType Type => ChannelType.ForumGuildChannel;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;

    public int Position { get; } = jsonModel.Position.GetValueOrDefault();

    public ulong? ParentId { get; } = jsonModel.ParentId;

    public ulong GuildId { get; } = guildId;

    public override string ToString() => $"<#{Id}>";

    public override bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) => Mention.TryFormatChannel(destination, out charsWritten, Id);
}

public partial interface IMaybeObfuscatedMediaGuildChannel : IMaybeObfuscatedThreadOnlyGuildChannel;

public sealed partial class MediaGuildChannel(JsonChannel jsonModel, ulong guildId, RestClient client) : ClientEntity(jsonModel, client), IMaybeObfuscatedMediaGuildChannel, IThreadOnlyGuildChannel
{
    public ChannelType Type => ChannelType.MediaGuildChannel;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;

    public int Position { get; } = jsonModel.Position.GetValueOrDefault();

    public ulong? ParentId { get; } = jsonModel.ParentId;

    public ulong GuildId { get; } = guildId;

    public string Name { get; } = jsonModel.Name!;

    public Permissions? Permissions { get; } = jsonModel.Permissions;

    public Permissions? AppPermissions { get; } = jsonModel.AppPermissions;

    public IReadOnlyDictionary<ulong, PermissionOverwrite> PermissionOverwrites { get; } = jsonModel.PermissionOverwrites is { } permissionOverwrites
        ? permissionOverwrites.ToDictionary(p => p.Id, p => new PermissionOverwrite(p))
        : [];

    public bool Nsfw { get; } = jsonModel.Nsfw.GetValueOrDefault();

    public string? Topic { get; } = jsonModel.Topic;

    public ulong? LastMessageId { get; } = jsonModel.LastMessageId;

    public DateTimeOffset? LastPinAt { get; } = jsonModel.LastPinAt;

    public int? SlowmodeSeconds { get; } = jsonModel.SlowmodeSeconds;

    public ThreadArchiveDuration? DefaultAutoArchiveDuration { get; } = jsonModel.DefaultAutoArchiveDuration;

    public IReadOnlyList<ForumTag>? AvailableTags { get; } = [.. jsonModel.AvailableTags!.Select(t => new ForumTag(t))];

    public ForumGuildChannelDefaultReaction? DefaultReactionEmoji { get; } = jsonModel.DefaultReactionEmoji is { } defaultReactionEmoji ? new ForumGuildChannelDefaultReaction(defaultReactionEmoji) : null;

    public int? DefaultThreadSlowmodeSeconds { get; } = jsonModel.DefaultThreadSlowmodeSeconds;

    public SortOrderType? DefaultSortOrder { get; } = jsonModel.DefaultSortOrder;

    public ForumLayoutType? DefaultForumLayout { get; } = jsonModel.DefaultForumLayout;

    public override string ToString() => $"<#{Id}>";

    public override bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) => Mention.TryFormatChannel(destination, out charsWritten, Id);
}

public sealed partial class ObfuscatedMediaGuildChannel(JsonChannel jsonModel, ulong guildId, RestClient client) : ClientEntity(jsonModel, client), IMaybeObfuscatedMediaGuildChannel, IObfuscatedThreadOnlyGuildChannel
{
    public ChannelType Type => ChannelType.MediaGuildChannel;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;

    public int Position { get; } = jsonModel.Position.GetValueOrDefault();

    public ulong? ParentId { get; } = jsonModel.ParentId;

    public ulong GuildId { get; } = guildId;

    public override string ToString() => $"<#{Id}>";

    public override bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) => Mention.TryFormatChannel(destination, out charsWritten, Id);
}

public partial interface IMaybeObfuscatedApplicationGuildChannel : IMaybeObfuscatedGuildChannel, IMessageableChannel;

public sealed partial class ApplicationGuildChannel(JsonChannel jsonModel, ulong guildId, RestClient client) : ClientEntity(jsonModel, client), IMaybeObfuscatedApplicationGuildChannel, IGuildChannel, IMessageChannel
{
    public ChannelType Type => ChannelType.ApplicationGuildChannel;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;

    public int Position { get; } = jsonModel.Position.GetValueOrDefault();

    public ulong? ParentId { get; } = jsonModel.ParentId;

    public ulong GuildId { get; } = guildId;

    public string Name { get; } = jsonModel.Name!;

    public Permissions? Permissions { get; } = jsonModel.Permissions;

    public Permissions? AppPermissions { get; } = jsonModel.AppPermissions;

    public IReadOnlyDictionary<ulong, PermissionOverwrite> PermissionOverwrites { get; } = jsonModel.PermissionOverwrites is { } permissionOverwrites
        ? permissionOverwrites.ToDictionary(p => p.Id, p => new PermissionOverwrite(p))
        : [];

    public ulong? LastMessageId { get; } = jsonModel.LastMessageId;

    public DateTimeOffset? LastPinAt { get; } = jsonModel.LastPinAt;

    public string? Topic { get; } = jsonModel.Topic;

    public int? SlowmodeSeconds { get; } = jsonModel.SlowmodeSeconds;

    public bool Nsfw { get; } = jsonModel.Nsfw.GetValueOrDefault();

    public ThreadArchiveDuration DefaultAutoArchiveDuration { get; } = jsonModel.DefaultAutoArchiveDuration.GetValueOrDefault();

    public int? DefaultThreadSlowmodeSeconds { get; } = jsonModel.DefaultThreadSlowmodeSeconds;

    public ulong? ApplicationId { get; } = jsonModel.ApplicationId;

    public override string ToString() => $"<#{Id}>";

    public override bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) => Mention.TryFormatChannel(destination, out charsWritten, Id);
}

public sealed partial class ObfuscatedApplicationGuildChannel(JsonChannel jsonModel, ulong guildId, RestClient client) : ClientEntity(jsonModel, client), IMaybeObfuscatedApplicationGuildChannel, IObfuscatedGuildChannel
{
    public ChannelType Type => ChannelType.ApplicationGuildChannel;

    public ChannelFlags? Flags { get; } = jsonModel.Flags;

    public int Position { get; } = jsonModel.Position.GetValueOrDefault();

    public ulong? ParentId { get; } = jsonModel.ParentId;

    public ulong GuildId { get; } = guildId;

    public override string ToString() => $"<#{Id}>";

    public override bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) => Mention.TryFormatChannel(destination, out charsWritten, Id);
}
