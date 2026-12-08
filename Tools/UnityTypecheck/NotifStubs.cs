// Typecheck stubs: com.unity.mobile.notifications (yalnız derleme denetimi)
using System;
namespace Unity.Notifications.Android
{
    public enum Importance { None, Low, Default, High }
    public enum PermissionStatus { NotRequested, Allowed, Denied, DeniedDontAskAgain, RequestPending, NotificationsBlockedForApp }
    public class AndroidNotificationChannel { public AndroidNotificationChannel(string id, string name, string description, Importance importance) { } }
    public struct AndroidNotification { public string Title, Text, SmallIcon, LargeIcon; public DateTime FireTime; }
    public class PermissionRequest { public PermissionStatus Status => PermissionStatus.Allowed; }
    public static class AndroidNotificationCenter
    {
        public static void RegisterNotificationChannel(AndroidNotificationChannel c) { }
        public static void CancelAllScheduledNotifications() { }
        public static int SendNotification(AndroidNotification n, string channel) => 0;
    }
}
namespace Unity.Notifications.iOS
{
    [Flags] public enum AuthorizationOption { None = 0, Badge = 1, Sound = 2, Alert = 4 }
    public class AuthorizationRequest : IDisposable { public AuthorizationRequest(AuthorizationOption o, bool reg) { } public bool IsFinished => true; public bool Granted => true; public void Dispose() { } }
    public interface iOSNotificationTrigger { }
    public struct iOSNotificationCalendarTrigger : iOSNotificationTrigger { public int? Year, Month, Day, Hour, Minute, Second; public bool Repeats; }
    public class iOSNotification { public string Identifier, Title, Body; public bool ShowInForeground; public iOSNotificationTrigger Trigger; }
    public static class iOSNotificationCenter
    {
        public static void RemoveAllScheduledNotifications() { }
        public static int ApplicationBadge { get; set; }
        public static void ScheduleNotification(iOSNotification n) { }
    }
}
