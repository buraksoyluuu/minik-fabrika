// Minik Fabrika: sesli anlatım (iOS, AVSpeechSynthesizer). Çevrimdışı, cihaz sesleri; veri gönderilmez.
#import <AVFoundation/AVFoundation.h>

static AVSpeechSynthesizer *mfSynth = nil;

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
    int MFHasVoice(const char *lang)
    {
        NSString *code = [NSString stringWithUTF8String:lang];
        return [AVSpeechSynthesisVoice voiceWithLanguage:code] != nil ? 1 : 0;
    }

    void MFSpeak(const char *text, const char *lang, float rate, float pitch)
    {
        if (mfSynth == nil) mfSynth = [[AVSpeechSynthesizer alloc] init];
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
