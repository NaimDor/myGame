#import <UIKit/UIKit.h>

extern "C" UIViewController *UnityGetGLViewController();

// The iPhone's own share sheet, for sending a room code to friends.
extern "C" void RaccoonShare(const char *text)
{
    UIViewController *over = UnityGetGLViewController();
    if (over == nil || text == NULL || over.presentedViewController != nil) return;
    UIActivityViewController *sheet = [[UIActivityViewController alloc] initWithActivityItems:@[[NSString stringWithUTF8String:text]] applicationActivities:nil];
    // An iPad shows it as a bubble and needs to know where.
    sheet.popoverPresentationController.sourceView = over.view;
    sheet.popoverPresentationController.sourceRect = CGRectMake(CGRectGetMidX(over.view.bounds), CGRectGetMidY(over.view.bounds), 1, 1);
    [over presentViewController:sheet animated:YES completion:nil];
}
