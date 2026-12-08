// The share sheet for The Chain (picture + text).
#import <UIKit/UIKit.h>

extern UIViewController* UnityGetGLViewController();

extern "C" void _ChainShare(const char* path, const char* text)
{
    NSString* p = [NSString stringWithUTF8String:path];
    NSString* t = [NSString stringWithUTF8String:text];
    NSMutableArray* items = [NSMutableArray arrayWithObject:t];
    UIImage* img = [UIImage imageWithContentsOfFile:p];
    if (img != nil) [items addObject:img];

    UIActivityViewController* vc = [[UIActivityViewController alloc] initWithActivityItems:items applicationActivities:nil];
    UIViewController* root = UnityGetGLViewController();
    // iPad shows the sheet as a popover: it needs a place to point at.
    if (vc.popoverPresentationController != nil)
    {
        vc.popoverPresentationController.sourceView = root.view;
        vc.popoverPresentationController.sourceRect = CGRectMake(root.view.bounds.size.width / 2, root.view.bounds.size.height / 2, 1, 1);
        vc.popoverPresentationController.permittedArrowDirections = 0;
    }
    [root presentViewController:vc animated:YES completion:nil];
}
