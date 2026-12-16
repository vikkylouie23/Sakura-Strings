// SPDX-License-Identifier: GPL-3.0-only
#import <AVFoundation/AVFoundation.h>
#import <AudioToolbox/AudioToolbox.h>
#import <CoreAudio/CoreAudio.h>
#include <stdatomic.h>
#include <mach/mach_time.h>
#include <string.h>
#define SIZE 131072
static _Atomic unsigned writeAt,readAt,drops;
static float ring[SIZE],block[8192];
static double times[SIZE],scale,rate;
static AudioUnit unit;
static AudioDeviceID device;
static int err;
static double nowSec(void){return mach_absolute_time()*scale;}
// List input-capable endpoints. Match an explicit selection by UID, never by changing system defaults.
static NSString *selected;
static int selectedChannel;
static NSString *deviceString(AudioDeviceID id,AudioObjectPropertySelector sel){
 AudioObjectPropertyAddress a={sel,kAudioObjectPropertyScopeGlobal,0};
 CFStringRef s=NULL; UInt32 z=sizeof(s);
 if(AudioObjectGetPropertyData(id,&a,0,NULL,&z,&s)||!s)return nil;
 return CFBridgingRelease(s);
}
static UInt32 inputs(AudioDeviceID id){
 AudioObjectPropertyAddress a={kAudioDevicePropertyStreamConfiguration,kAudioObjectPropertyScopeInput,0};
 UInt32 bytes=0;
 if(AudioObjectGetPropertyDataSize(id,&a,0,NULL,&bytes)||bytes<sizeof(UInt32))return 0;
 AudioBufferList *list=(AudioBufferList*)malloc(bytes);UInt32 count=0;
 if(!list)return 0;
 if(!AudioObjectGetPropertyData(id,&a,0,NULL,&bytes,list))
  for(int i=0;i<list->mNumberBuffers;i++)count+=list->mBuffers[i].mNumberChannels;
 free(list);return count;
}
static AudioDeviceID enumerate(NSMutableArray *results){
 AudioObjectPropertyAddress p={kAudioHardwarePropertyDevices,kAudioObjectPropertyScopeGlobal,0};
 AudioDeviceID ids[256]; UInt32 n=sizeof(ids);
 if(AudioObjectGetPropertyData(kAudioObjectSystemObject,&p,0,NULL,&n,ids))return 0;
 for(int i=0;i<n/sizeof(*ids);i++){
    NSString *name=deviceString(ids[i],kAudioObjectPropertyName);
    NSString *uid=deviceString(ids[i],kAudioDevicePropertyDeviceUID);
    if(!name||!uid)continue;
    BOOL match=selected?[uid isEqualToString:selected]:[name isEqualToString:@"Universal Audio Thunderbolt"];
    if(!results&&!match)continue;
    UInt32 channels=inputs(ids[i]);
    if(!channels)continue;
    if(results)[results addObject:[NSString stringWithFormat:@"%@\t%@\t%u",[[uid dataUsingEncoding:NSUTF8StringEncoding] base64EncodedStringWithOptions:0],[[name dataUsingEncoding:NSUTF8StringEncoding] base64EncodedStringWithOptions:0],channels]];
    else if(selectedChannel>=0&&selectedChannel<channels)return ids[i];
 }
 return 0;
}
static AudioDeviceID scan(void){@autoreleasepool{return enumerate(nil);}}
int SGRoutes(char *dest,int size){
 @autoreleasepool{
  NSMutableArray *v=[NSMutableArray array];enumerate(v);
  return [[v componentsJoinedByString:@"\n"] getCString:dest maxLength:size encoding:NSUTF8StringEncoding]?1:0;
 }
}
int SGSelect(const char *text,int ch){
 if(unit||ch<0)return 0;
 @autoreleasepool{
  NSString *uid=nil;
  if(text&&*text){
   NSData *raw=[[NSData alloc] initWithBase64EncodedString:[NSString stringWithUTF8String:text] options:0];
   uid=[[NSString alloc] initWithData:raw encoding:NSUTF8StringEncoding];
   if(!uid.length)return 0;
  }
  selected=uid;selectedChannel=ch;return 1;
 }
}
int SGAvailable(void){return scan()!=0;}
int SGPermission(int ask){
 AVAuthorizationStatus s=[AVCaptureDevice authorizationStatusForMediaType:AVMediaTypeAudio];
 if(s==AVAuthorizationStatusAuthorized)return 1;
 if(s!=AVAuthorizationStatusNotDetermined)return -1;
 if(ask)[AVCaptureDevice requestAccessForMediaType:AVMediaTypeAudio completionHandler:^(BOOL ok){}];
 return 0;
}
static OSStatus grab(void *ref,AudioUnitRenderActionFlags *flags,const AudioTimeStamp *when,UInt32 bus,UInt32 frames,AudioBufferList *unused){
 if(frames>8192)return 0;
 AudioBufferList a={.mNumberBuffers=1,.mBuffers={{1,frames*sizeof(float),block}}};
 if(AudioUnitRender(unit,flags,when,1,frames,&a))return 0;
 unsigned w=atomic_load_explicit(&writeAt,memory_order_relaxed),r=atomic_load_explicit(&readAt,memory_order_acquire);
 if(w-r+frames>=SIZE){atomic_fetch_add(&drops,1);return 0;}
 double base=(when->mFlags & kAudioTimeStampHostTimeValid)?when->mHostTime*scale:nowSec()-frames/rate;
 for(unsigned j=0;j<frames;j++){unsigned k=(w+j)&(SIZE-1);ring[k]=block[j];times[k]=base+j/rate;}
 atomic_store_explicit(&writeAt,w+frames,memory_order_release);return 0;
}
void SGClose(void){
 if(unit){AudioOutputUnitStop(unit);AudioUnitUninitialize(unit);AudioComponentInstanceDispose(unit);unit=NULL;}
}
#define CHECK(f) if((err=(f))!=0){SGClose();return -1;}
int SGError(void){return err;}
int SGOpen(void){
 SGClose();if(SGPermission(0)!=1||!(device=scan()))return 0;
 mach_timebase_info_data_t t;mach_timebase_info(&t);scale=1.e-9*t.numer/t.denom;
 AudioObjectPropertyAddress p={kAudioDevicePropertyNominalSampleRate,kAudioObjectPropertyScopeGlobal,0};UInt32 n=sizeof(rate);
 CHECK(AudioObjectGetPropertyData(device,&p,0,NULL,&n,&rate))
 if(rate<32000||rate>192000)return -2;
 AudioComponentDescription d={kAudioUnitType_Output,kAudioUnitSubType_HALOutput,kAudioUnitManufacturer_Apple,0,0};
 AudioComponent c=AudioComponentFindNext(NULL,&d);if(!c)return -3;
 CHECK(AudioComponentInstanceNew(c,&unit))
 UInt32 on=1,off=0;
 CHECK(AudioUnitSetProperty(unit,kAudioOutputUnitProperty_EnableIO,kAudioUnitScope_Input,1,&on,4))
 CHECK(AudioUnitSetProperty(unit,kAudioOutputUnitProperty_EnableIO,kAudioUnitScope_Output,0,&off,4))
 CHECK(AudioUnitSetProperty(unit,kAudioOutputUnitProperty_CurrentDevice,kAudioUnitScope_Global,0,&device,sizeof(device)))
 AudioStreamBasicDescription fmt={rate,kAudioFormatLinearPCM,kAudioFormatFlagsNativeFloatPacked|kAudioFormatFlagIsNonInterleaved,4,1,4,1,32,0};
 CHECK(AudioUnitSetProperty(unit,kAudioUnitProperty_StreamFormat,kAudioUnitScope_Output,1,&fmt,sizeof(fmt)))
 SInt32 mic1=selectedChannel;
 CHECK(AudioUnitSetProperty(unit,kAudioOutputUnitProperty_ChannelMap,kAudioUnitScope_Output,1,&mic1,sizeof(mic1)))
 AURenderCallbackStruct cb={grab,NULL};
 CHECK(AudioUnitSetProperty(unit,kAudioOutputUnitProperty_SetInputCallback,kAudioUnitScope_Global,0,&cb,sizeof(cb)))
 writeAt=readAt=drops=0;
 CHECK(AudioUnitInitialize(unit))
 CHECK(AudioOutputUnitStart(unit))
 return (int)rate;
}
int SGRead(float *result,int max,double *age){
 unsigned r=atomic_load_explicit(&readAt,memory_order_relaxed),w=atomic_load_explicit(&writeAt,memory_order_acquire);
 int cnt=MIN((unsigned)max,w-r);if(cnt==0)return 0;
 *age=nowSec()-times[r&(SIZE-1)];
 for(int i=0;i<cnt;i++)result[i]=ring[(r+i)&(SIZE-1)];
 atomic_store_explicit(&readAt,r+cnt,memory_order_release);
 return cnt;
}

// Only the device label uses system text. Device names may contain arbitrary scripts.
#import <CoreText/CoreText.h>
int SGLabel(const char *text,unsigned char *rgba,int size){
 @autoreleasepool{
    if(!text||!rgba||size!=1280*200*4)return 0;
    NSString *name=[NSString stringWithUTF8String:text];
    if(!name.length)return 0;
    memset(rgba,0,size);
    CGColorSpaceRef space=CGColorSpaceCreateDeviceRGB();
    CGContextRef g=CGBitmapContextCreate(rgba,1280,200,8,1280*4,space,kCGImageAlphaPremultipliedLast|kCGBitmapByteOrder32Big);
    CGColorSpaceRelease(space);
    if(!g)return 0;
    CTFontRef font=CTFontCreateUIFontForLanguage(kCTFontUIFontSystem,84,NULL);
    NSDictionary *attrs=@{(__bridge NSString*)kCTFontAttributeName:(__bridge id)font,(__bridge NSString*)kCTForegroundColorFromContextAttributeName:@YES};
    NSAttributedString *str=[[NSAttributedString alloc] initWithString:name attributes:attrs];
    CTLineRef line=CTLineCreateWithAttributedString((__bridge CFAttributedStringRef)str);
    CGRect bounds=CTLineGetBoundsWithOptions(line,kCTLineBoundsUseGlyphPathBounds);
    CGFloat k=MIN(1,1230/MAX(1,bounds.size.width));
    CGContextTranslateCTM(g,640,100);CGContextScaleCTM(g,k,-k);
    CGContextSetRGBFillColor(g,1,1,1,1);
    CGContextSetTextPosition(g,-CGRectGetMidX(bounds),-CGRectGetMidY(bounds));CTLineDraw(line,g);
    CFRelease(line);CFRelease(font);CGContextRelease(g);
    return 1;
 }
}
