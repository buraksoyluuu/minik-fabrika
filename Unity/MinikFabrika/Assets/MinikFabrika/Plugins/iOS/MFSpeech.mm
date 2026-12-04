// Minik Fabrika: sesli anlatım (iOS, AVSpeechSynthesizer). Çevrimdışı, cihaz sesleri; veri gönderilmez.
#import <AVFoundation/AVFoundation.h>

static AVSpeechSynthesizer *mfSynth = nil;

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
        u.voice = [AVSpeechSynthesisVoice voiceWithLanguage:[NSString stringWithUTF8String:lang]];
        u.rate = AVSpeechUtteranceDefaultSpeechRate * rate;
        u.pitchMultiplier = pitch;
        [mfSynth speakUtterance:u];
    }

    void MFStopSpeaking()
    {
        if (mfSynth != nil) [mfSynth stopSpeakingAtBoundary:AVSpeechBoundaryImmediate];
    }
}
