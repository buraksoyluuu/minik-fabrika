// Minik Fabrika: "Büyüğüne göster → Paylaş" — iOS'un kendi paylaşma menüsü. Veri hiçbir yere gönderilmez; nereye paylaşılacağını büyük seçer.
#import <UIKit/UIKit.h>

extern "C" UIViewController* UnityGetGLViewController(void);

extern "C" void MFShareImage(const char* path, const char* text)
{
    NSMutableArray *items = [NSMutableArray array];
    if (path != NULL)
    {
        UIImage *img = [UIImage imageWithContentsOfFile:[NSString stringWithUTF8String:path]];
        if (img != nil) [items addObject:img];
    }
    if (text != NULL && strlen(text) > 0) [items addObject:[NSString stringWithUTF8String:text]];
    if (items.count == 0) return;
    dispatch_async(dispatch_get_main_queue(), ^{
        UIViewController *root = UnityGetGLViewController();
        if (root == nil) return;
        UIActivityViewController *vc = [[UIActivityViewController alloc] initWithActivityItems:items applicationActivities:nil];
        // iPad: menü bir noktaya bağlanmak zorunda (yoksa çöker)
        vc.popoverPresentationController.sourceView = root.view;
        vc.popoverPresentationController.sourceRect = CGRectMake(CGRectGetMidX(root.view.bounds), CGRectGetMidY(root.view.bounds), 1, 1);
        vc.popoverPresentationController.permittedArrowDirections = 0;
        [root presentViewController:vc animated:YES completion:nil];
    });
}
