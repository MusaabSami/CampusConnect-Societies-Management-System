USE SocietiesManagementDB;
GO

-- University-wide society performance report
SELECT
    s.Name AS Society,
    s.Category,
    s.Status,
    COUNT(DISTINCT CASE WHEN sm.Status = 'Approved' THEN sm.StudentId END) AS ActiveMembers,
    COUNT(DISTINCT e.EventId) AS TotalEvents,
    COUNT(DISTINCT er.RegistrationId) AS EventRegistrations
FROM Societies s
LEFT JOIN SocietyMemberships sm ON sm.SocietyId = s.SocietyId
LEFT JOIN Events e ON e.SocietyId = s.SocietyId
LEFT JOIN EventRegistrations er ON er.EventId = e.EventId
GROUP BY s.Name, s.Category, s.Status
ORDER BY s.Name;

-- Pending approvals for administration
SELECT EventId, Title, Venue, StartDateTime, EndDateTime
FROM Events
WHERE Status = 'PendingApproval'
ORDER BY StartDateTime;

SELECT SocietyId, Name, Category, CreatedAt
FROM Societies
WHERE Status = 'Pending'
ORDER BY CreatedAt;
