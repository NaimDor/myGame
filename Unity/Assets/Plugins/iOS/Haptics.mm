#import <UIKit/UIKit.h>

// Short, precise taps from the iPhone's Taptic Engine. Kinds match Haptics.cs. Phones without the engine ignore the calls.
extern "C" void RaccoonHaptic(int kind)
{
    static UIImpactFeedbackGenerator *impact[3];
    static UINotificationFeedbackGenerator *notice;
    if (notice == nil)
    {
        impact[0] = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
        impact[1] = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleMedium];
        impact[2] = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleHeavy];
        notice = [[UINotificationFeedbackGenerator alloc] init];
    }
    if (kind >= 0 && kind < 3) { [impact[kind] impactOccurred]; [impact[kind] prepare]; }
    else if (kind == 3) [notice notificationOccurred:UINotificationFeedbackTypeSuccess];
    else if (kind == 4) [notice notificationOccurred:UINotificationFeedbackTypeError];
}
