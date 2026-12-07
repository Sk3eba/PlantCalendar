namespace PlantCalendar.Api.DTOs;

public record WateringReminderDto
(
    int PlantId,
    string PlantName,
    string Species,
    DateTime WateringDate
);
