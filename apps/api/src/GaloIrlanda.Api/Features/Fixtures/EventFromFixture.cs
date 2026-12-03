using GaloIrlanda.Api.Domain;

namespace GaloIrlanda.Api.Features.Fixtures;

/// <summary>Como um evento de jogo acompanha a partida de origem (ADR 0020).</summary>
public static class EventFromFixture
{
    /// <summary>Título inicial: o Atlético vem sempre primeiro, jogue em casa ou fora. Depois o admin pode editar.</summary>
    public static string Title(string opponent) => $"Atlético x {opponent}";

    /// <summary>
    /// Horário, adversário e competição seguem a fonte. O status só muda quando o jogo é adiado ou cancelado, ou
    /// quando um adiado volta ao calendário: "em votação" e "confirmado" são decisão da torcida (ADR 0015).
    /// </summary>
    public static void Apply(Event ev, Fixture fixture)
    {
        ev.StartsAt = fixture.StartsAt;
        ev.Opponent = fixture.Opponent;
        ev.Competition = fixture.Competition;

        switch (fixture.Status)
        {
            case FixtureStatus.Postponed:
                ev.Status = EventStatus.Postponed;
                break;
            case FixtureStatus.Cancelled:
                ev.Status = EventStatus.Cancelled;
                break;
            default:
                if (ev.Status == EventStatus.Postponed) ev.Status = EventStatus.Scheduled;
                break;
        }
    }
}
