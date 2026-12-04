using NetCord.Gateway;

namespace NetCord.Services.Commands.TypeReaders;

public class ChannelTypeReader<TContext> : CommandTypeParser<TContext> where TContext : ICommandContext
{
    public override ValueTask<CommandTypeParserResult> ParseAsync(ReadOnlyMemory<char> input, TContext context, CommandParameter<TContext> parameter, CommandServiceConfiguration<TContext> configuration, IServiceProvider? serviceProvider)
    {
        var guild = context.Message.Guild;
        if (guild is null)
        {
            var channel = context.Message.Channel;
            if (channel is not null)
                return new(GetChannel<IChannel>(channel, input.Span));
        }
        else
            return new(GetGuildChannel<IChannel>(guild, input.Span));

        return new(CommandTypeParserResult.Fail("The channel was not found."));
    }

    protected CommandTypeParserResult GetChannel<T>(IMessageableChannel channel, ReadOnlySpan<char> input)
    {
        if (Mention.TryParseChannel(input, out var id))
        {
            if (id == channel.Id && channel is T t)
                return CommandTypeParserResult.Success(t);
        }

        if (channel is INamedChannel namedChannel)
        {
            if (input.SequenceEqual(namedChannel.Name) && channel is T t)
                return CommandTypeParserResult.Success(t);
        }

        if (Snowflake.TryParse(input, out id))
        {
            if (id == channel.Id && channel is T t)
                return CommandTypeParserResult.Success(t);
        }

        return CommandTypeParserResult.Fail("The channel was not found.");
    }

    protected CommandTypeParserResult GetGuildChannel<T>(Guild guild, ReadOnlySpan<char> input)
    {
        var channels = guild.Channels;
        var threads = guild.ActiveThreads;

        // by mention
        if (Mention.TryParseChannel(input, out var id))
        {
            if (channels.TryGetValue(id, out var channel))
            {
                if (channel is T t)
                    return CommandTypeParserResult.Success(t);
            }
            else if (threads.TryGetValue(id, out var thread))
            {
                if (thread is T t)
                    return CommandTypeParserResult.Success(t);
            }
        }

        // by name
        if (input.Length <= 100)
        {
            using var enumerator = channels.Values.OfType<INamedChannel>().Concat((IEnumerable<INamedChannel>)threads.Values).GetEnumerator();
            while (enumerator.MoveNext())
            {
                var current = enumerator.Current;
                if (input.SequenceEqual(current.Name) && current is T t)
                {
                    while (enumerator.MoveNext())
                    {
                        var current2 = enumerator.Current;
                        if (input.SequenceEqual(current2.Name) && current2 is T)
                            return CommandTypeParserResult.Fail("Too many channels found.");
                    }
                    return CommandTypeParserResult.Success(t);
                }
            }

            using var enumerator2 = threads.Values.GetEnumerator();
        }

        // by id
        if (Snowflake.TryParse(input, out id))
        {
            if (channels.TryGetValue(id, out var channel))
            {
                if (channel is T t)
                    return CommandTypeParserResult.Success(t);
            }
            else if (threads.TryGetValue(id, out var thread))
            {
                if (thread is T t)
                    return CommandTypeParserResult.Success(t);
            }
        }

        return CommandTypeParserResult.Fail("The channel was not found.");
    }
}
