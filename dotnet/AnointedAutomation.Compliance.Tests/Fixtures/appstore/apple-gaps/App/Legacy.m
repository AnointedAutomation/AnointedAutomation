// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

#import <Foundation/Foundation.h>

static NSString *const ExampleApiKey = @"AIzaSyA1234567890abcdefghijklmnopqrstuv";

@implementation AppDelegate

- (void)start {
    Class privateClass = NSClassFromString(@"UIViewController");
    NSLog(@"%@", privateClass);
    STPAPIClient *client = [STPAPIClient sharedClient];
    NSLog(@"%@", client);
}

@end
