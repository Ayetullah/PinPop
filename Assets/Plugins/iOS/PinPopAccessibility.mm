#import <UIKit/UIKit.h>
extern "C" int PinPopReducedMotion() { return UIAccessibilityIsReduceMotionEnabled() ? 1 : 0; }
extern "C" void PinPopImpactHaptic(int strong) {
    dispatch_async(dispatch_get_main_queue(), ^{
        UIImpactFeedbackGenerator *feedback = [[UIImpactFeedbackGenerator alloc] initWithStyle:strong ? UIImpactFeedbackStyleMedium : UIImpactFeedbackStyleLight];
        [feedback prepare];
        [feedback impactOccurred];
    });
}
