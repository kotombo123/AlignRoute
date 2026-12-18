using AlignRoute.Api.Data;
using AlignRoute.Api.Hubs;
using AlignRoute.Api.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace AlignRoute.Api.Endpoints;

public static class SessionEndpoints
{
    public static void MapSessionEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/sessions");

        group.MapPost("/", async ([FromBody] CreateSessionRequest req, [FromServices] AppDbContext db) =>
        {
            var joinCode = GenerateJoinCode();

            var session = new Session
            {
                Destination = req.Destination,
                DurationDays = req.DurationDays,
                JoinCode = joinCode,
                Status = "Created"
            };

            var host = new Participant
            {
                Nickname = req.OrganizerNickname,
                IsOrganizer = true,
                Session = session,
                HasFinishedVoting = false
            };

            db.Sessions.Add(session);
            db.Participants.Add(host);
            await db.SaveChangesAsync();

            return Results.Ok(new
            {
                sessionId = session.Id,
                joinCode = session.JoinCode,
                participantId = host.Id
            });
        });

        group.MapGet("/{code}", async (string code, [FromServices] AppDbContext db) =>
        {
            var normalizedCode = code.Trim().ToUpperInvariant();

            var session = await db.Sessions
                .Include(s => s.Participants)
                .Include(s => s.Attractions)
                .FirstOrDefaultAsync(s => s.JoinCode == normalizedCode);

            if (session is null)
                return Results.NotFound(new { error = "Session not found." });

            var organizer = session.Participants.FirstOrDefault(p => p.IsOrganizer);

            return Results.Ok(new
            {
                id = session.Id,
                destination = session.Destination,
                durationDays = session.DurationDays,
                language = session.Language,
                joinCode = session.JoinCode,
                status = session.Status,
                organizerName = organizer?.Nickname ?? string.Empty,
                participants = session.Participants.Select(p => new
                {
                    id = p.Id,
                    nickname = p.Nickname,
                    isOrganizer = p.IsOrganizer,
                    hasFinishedVoting = p.HasFinishedVoting,
                    sessionId = p.SessionId
                }),
                attractions = session.Attractions.Select(a => new
                {
                    id = a.Id,
                    sessionId = a.SessionId,
                    name = a.Name,
                    description = a.Description,
                    category = a.Category,
                    latitude = a.Latitude,
                    longitude = a.Longitude,
                    imageUrl = a.ImageUrl
                })
            });
        });

        group.MapGet("/{id:int}/status", async (int id, [FromServices] AppDbContext db) =>
        {
            var session = await db.Sessions
                .Include(s => s.Participants)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (session is null)
                return Results.NotFound(new { error = "Session not found." });

            return Results.Ok(new
            {
                status = session.Status,
                participants = session.Participants.Select(p => new
                {
                    id = p.Id,
                    nickname = p.Nickname,
                    isOrganizer = p.IsOrganizer,
                    hasFinishedVoting = p.HasFinishedVoting,
                    sessionId = p.SessionId
                })
            });
        });

        group.MapGet("/{id:int}/cards/{participantId:int}", async (int id, int participantId, [FromServices] AppDbContext db) =>
        {
            var attractions = await db.Attractions
                .Where(a => a.SessionId == id)
                .Select(a => new
                {
                    id = a.Id,
                    sessionId = a.SessionId,
                    name = a.Name,
                    description = a.Description,
                    category = a.Category,
                    latitude = a.Latitude,
                    longitude = a.Longitude,
                    imageUrl = a.ImageUrl
                })
                .ToListAsync();

            return Results.Ok(attractions);
        });

        group.MapPost("/{code}/join", async (
            string code,
            [FromBody] JoinSessionRequest req,
            [FromServices] AppDbContext db,
            [FromServices] IHubContext<SessionHub> hubContext) =>
        {
            var normalizedCode = code.Trim().ToUpperInvariant();
            var session = await db.Sessions.FirstOrDefaultAsync(s => s.JoinCode == normalizedCode);
            if (session is null)
                return Results.NotFound(new { error = "Session not found." });

            var participant = new Participant
            {
                Nickname = req.Nickname,
                IsOrganizer = false,
                SessionId = session.Id,
                HasFinishedVoting = false
            };

            db.Participants.Add(participant);
            await db.SaveChangesAsync();

            await hubContext.Clients.Group(session.Id.ToString())
                .SendAsync("ParticipantJoined", new
                {
                    participantId = participant.Id,
                    nickname = participant.Nickname
                });

            return Results.Ok(new
            {
                sessionId = session.Id,
                participantId = participant.Id
            });
        });

        group.MapPost("/{id:int}/vote", async (
            int id,
            [FromBody] VoteRequest req,
            [FromServices] AppDbContext db,
            [FromServices] IHubContext<SessionHub> hubContext) =>
        {
            var sessionExists = await db.Sessions.AnyAsync(s => s.Id == id);
            if (!sessionExists)
                return Results.NotFound(new { error = "Session not found." });

            var attractionExists = await db.Attractions
                .AnyAsync(a => a.Id == req.AttractionId && a.SessionId == id);
            if (!attractionExists)
                return Results.NotFound(new { error = "Attraction not found in this session." });

            var participantExists = await db.Participants
                .AnyAsync(p => p.Id == req.ParticipantId && p.SessionId == id);
            if (!participantExists)
                return Results.NotFound(new { error = "Participant not found in this session." });

            var vote = await db.Votes
                .FirstOrDefaultAsync(v =>
                    v.ParticipantId == req.ParticipantId &&
                    v.AttractionId == req.AttractionId);

            if (vote != null)
            {
                vote.SessionId = id;
                vote.IsPositive = req.IsPositive;
            }
            else
            {
                db.Votes.Add(new Vote
                {
                    SessionId = id,
                    ParticipantId = req.ParticipantId,
                    AttractionId = req.AttractionId,
                    IsPositive = req.IsPositive
                });
            }

            await db.SaveChangesAsync();

            await hubContext.Clients.Group(id.ToString())
                .SendAsync("VoteUpdate", new
                {
                    sessionId = id,
                    participantId = req.ParticipantId,
                    attractionId = req.AttractionId,
                    isPositive = req.IsPositive
                });

            return Results.Ok(new
            {
                sessionId = id,
                participantId = req.ParticipantId,
                attractionId = req.AttractionId,
                isPositive = req.IsPositive
            });
        });

        group.MapGet("/{id:int}/votes-summary", async (int id, [FromServices] AppDbContext db) =>
        {
            var sessionExists = await db.Sessions.AnyAsync(s => s.Id == id);
            if (!sessionExists)
                return Results.NotFound(new { error = "Session not found." });

            var attractions = await db.Attractions
                .Where(a => a.SessionId == id)
                .Select(a => new { a.Id, a.Name, a.Category })
                .ToListAsync();

            var votes = await db.Votes
                .Where(v => v.SessionId == id ||
                    (v.SessionId == 0 &&
                     db.Attractions.Any(a => a.Id == v.AttractionId && a.SessionId == id) &&
                     db.Participants.Any(p => p.Id == v.ParticipantId && p.SessionId == id)))
                .ToListAsync();

            var totalParticipants = await db.Participants
                .CountAsync(p => p.SessionId == id);

            var summary = attractions
                .Select(a =>
                {
                    var attractionVotes = votes.Where(v => v.AttractionId == a.Id).ToList();
                    var yesCount = attractionVotes.Count(v => v.IsPositive);
                    var noCount = attractionVotes.Count(v => !v.IsPositive);

                    return new
                    {
                        attractionId = a.Id,
                        name = a.Name,
                        category = a.Category,
                        yesCount,
                        noCount,
                        score = yesCount - noCount,
                        totalVotes = attractionVotes.Count
                    };
                })
                .OrderByDescending(x => x.score)
                .ThenByDescending(x => x.yesCount)
                .ThenBy(x => x.attractionId)
                .ToList();

            return Results.Ok(new
            {
                sessionId = id,
                totalParticipants,
                totalVotes = votes.Count,
                attractions = summary
            });
        });

        group.MapPut("/{sessionId:int}/participants/{participantId:int}/done", async (
            int sessionId,
            int participantId,
            [FromServices] AppDbContext db,
            [FromServices] IHubContext<SessionHub> hubContext) =>
        {
            var participant = await db.Participants
                .FirstOrDefaultAsync(p => p.Id == participantId && p.SessionId == sessionId);

            if (participant == null)
                return Results.NotFound(new { error = "Participant not found." });

            participant.HasFinishedVoting = true;
            await db.SaveChangesAsync();

            await hubContext.Clients.Group(sessionId.ToString())
                .SendAsync("ParticipantFinished", new { participantId = participant.Id });

            return Results.Ok();
        });

        group.MapPost("/{id:int}/generate-plan", async (
            int id,
            [FromServices] AppDbContext db,
            [FromServices] IHubContext<SessionHub> hubContext) =>
        {
            var session = await db.Sessions.FindAsync(id);
            if (session is null)
                return Results.NotFound(new { error = "Session not found." });

            session.Status = "Completed";

            var mockItinerary = new Itinerary
            {
                SessionId = id,
                PlanJson = "{ \"message\": \"This is a placeholder itinerary. Planner integration is in progress.\" }"
            };

            db.Itineraries.Add(mockItinerary);
            await db.SaveChangesAsync();

            await hubContext.Clients.Group(id.ToString())
                .SendAsync("PlanGenerated", new { itineraryId = mockItinerary.Id });

            return Results.Ok();
        });

        group.MapGet("/{id:int}/itinerary", async (int id, [FromServices] AppDbContext db) =>
        {
            var itinerary = await db.Itineraries.FirstOrDefaultAsync(i => i.SessionId == id);
            return itinerary is null
                ? Results.NotFound(new { error = "Itinerary not found." })
                : Results.Ok(itinerary);
        });
    }

    private static string GenerateJoinCode()
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        return new string(Enumerable.Repeat(chars, 6)
            .Select(s => s[Random.Shared.Next(s.Length)]).ToArray());
    }
}

public record CreateSessionRequest(string Destination, int DurationDays, string OrganizerNickname);
public record JoinSessionRequest(string Nickname);
public record VoteRequest(int ParticipantId, int AttractionId, bool IsPositive);
