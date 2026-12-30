namespace SportHub.Domain.Entities;

public enum SportType { Football, Yoga, Fitness, Swimming, Basketball, Tennis }

public enum SkillLevel { Any, Beginner, Intermediate, Advanced }

public enum AgeCategory { Any, Kids, Teens, Adults }

public enum UserRole { Client, Admin }

public enum CardType { Standard, Premium, Corporate }

public enum BookingStatus { Pending, Confirmed, Completed, Cancelled }

public enum SubscriptionType { Single, Monthly, Corporate }

public enum NotificationType { Booking, Reminder, Bonus, News, Promotion }

[Flags]
public enum ExtraServices { None = 0, Equipment = 1, Towel = 2, PersonalTrainer = 4 }
