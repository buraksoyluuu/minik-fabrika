// Minik Fabrika: sesli anlatım (iOS, AVSpeechSynthesizer). Çevrimdışı, cihaz sesleri; veri gönderilmez.
#import <AVFoundation/AVFoundation.h>

#import <UIKit/UIKit.h>

static AVSpeechSynthesizer *mfSynth = nil;

// Ses oturumu: oyun sesi "Playback" kategorisinde çalar. Unity'nin varsayılanı (Ambient) telefon sessizdeyken
// (yan düğme / Eylem düğmesi) tüm oyun sesini kapatır; sesli anlatımla oynanan bir çocuk oyununda bu "ses yok"
// hatası gibi görünür. Oturum; uygulama öne gelince, kesinti (arama, alarm) bitince ve cihaz sesi bir cümleyi
// bitirince yeniden etkinleştirilir — konuşma motoru oturumu kapatıp Unity sesini susturabiliyor.
static void MFApplySession(void)
{
    AVAudioSession *s = [AVAudioSession sharedInstance];
    NSError *err = nil;
    if (![s.category isEqualToString:AVAudioSessionCategoryPlayback])
        [s setCategory:AVAudioSessionCategoryPlayback error:&err];
    [s setActive:YES error:&err];
    if (err != nil) NSLog(@"[MFAudio] %@", err.localizedDescription);
}

@interface MFAudioWatcher : NSObject <AVSpeechSynthesizerDelegate>
@end
@implementation MFAudioWatcher
- (void)appActive:(NSNotification *)n
{
    MFApplySession();
    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(0.6 * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{ MFApplySession(); });   // Unity kendi ayarını yaptıktan sonra bir kez daha
}
- (void)interrupted:(NSNotification *)n
{
    NSNumber *type = n.userInfo[AVAudioSessionInterruptionTypeKey];
    if (type != nil && type.unsignedIntegerValue == AVAudioSessionInterruptionTypeEnded) MFApplySession();
}
- (void)speechSynthesizer:(AVSpeechSynthesizer *)synthesizer didFinishSpeechUtterance:(AVSpeechUtterance *)utterance { MFApplySession(); }
- (void)speechSynthesizer:(AVSpeechSynthesizer *)synthesizer didCancelSpeechUtterance:(AVSpeechUtterance *)utterance { MFApplySession(); }
@end
static MFAudioWatcher *mfWatcher = nil;

// O dil için cihazda kurulu en kaliteli sesi seçer (Premium > Enhanced > varsayılan); eşitlikte kadın sesi
// (inceltilince çocuk sesine daha yakın). Varsayılan "compact" ses belirgin biçimde robotik kalır.
static AVSpeechSynthesisVoice *MFBestVoice(NSString *code)
{
    NSString *prefix = [[code componentsSeparatedByString:@"-"] firstObject];
    AVSpeechSynthesisVoice *best = nil; NSInteger bestScore = -1;
    for (AVSpeechSynthesisVoice *v in [AVSpeechSynthesisVoice speechVoices])
    {
        if (![v.language hasPrefix:prefix]) continue;
        NSInteger score = (NSInteger)v.quality * 10;
        if ([v.language isEqualToString:code]) score += 3;
        if (@available(iOS 13.0, *)) { if (v.gender == AVSpeechSynthesisVoiceGenderFemale) score += 2; }
        if (score > bestScore) { bestScore = score; best = v; }
    }
    return best != nil ? best : [AVSpeechSynthesisVoice voiceWithLanguage:code];
}

extern "C" {
    void MFAudioSetup()
    {
        if (mfWatcher == nil)
        {
            mfWatcher = [[MFAudioWatcher alloc] init];
            NSNotificationCenter *nc = [NSNotificationCenter defaultCenter];
            [nc addObserver:mfWatcher selector:@selector(appActive:) name:UIApplicationDidBecomeActiveNotification object:nil];
            [nc addObserver:mfWatcher selector:@selector(interrupted:) name:AVAudioSessionInterruptionNotification object:nil];
        }
        MFApplySession();
    }

    int MFHasVoice(const char *lang)
    {
        NSString *code = [NSString stringWithUTF8String:lang];
        return [AVSpeechSynthesisVoice voiceWithLanguage:code] != nil ? 1 : 0;
    }

    void MFSpeak(const char *text, const char *lang, float rate, float pitch)
    {
        if (mfSynth == nil) { mfSynth = [[AVSpeechSynthesizer alloc] init]; MFAudioSetup(); mfSynth.delegate = mfWatcher; }
        [mfSynth stopSpeakingAtBoundary:AVSpeechBoundaryImmediate];
        AVSpeechUtterance *u = [AVSpeechUtterance speechUtteranceWithString:[NSString stringWithUTF8String:text]];
        u.voice = MFBestVoice([NSString stringWithUTF8String:lang]);
        u.rate = AVSpeechUtteranceDefaultSpeechRate * rate;
        u.pitchMultiplier = pitch;
        [mfSynth speakUtterance:u];
    }

    void MFStopSpeaking()
    {
        if (mfSynth != nil) [mfSynth stopSpeakingAtBoundary:AVSpeechBoundaryImmediate];
    }
}
