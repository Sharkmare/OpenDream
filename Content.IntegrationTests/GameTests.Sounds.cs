using System.Threading.Tasks;
using NUnit.Framework;
using OpenDreamRuntime;
using OpenDreamRuntime.Resources;
using OpenDreamShared.Network.Messages;

namespace Content.IntegrationTests;

public sealed partial class GameTests {
    [Test]
    public async Task SoundFileOutputPlaysAsSound() {
        var (_, server) = await Pair;
        await server.WaitAssertion(() => {
            var resourceManager = server.ResolveDependency<DreamResourceManager>();
            var oggResource = resourceManager.LoadResource("sound_output_probe.ogg");

            var oggMessage = DreamConnection.CreateSoundMessage(new DreamValue(oggResource), resourceManager);
            Assert.That(oggMessage, Is.Not.Null, "a raw .ogg file");
            Assert.That(oggMessage!.Format, Is.EqualTo(MsgSound.FormatType.Ogg));
            Assert.That(oggMessage.ResourceId, Is.EqualTo(oggResource.Id));
            Assert.That(oggMessage.SoundData.File, Is.EqualTo("sound_output_probe.ogg"));
            Assert.That(oggMessage.SoundData.Volume, Is.EqualTo(100));

            var wavMessage = DreamConnection.CreateSoundMessage(new DreamValue(resourceManager.LoadResource("sound_output_probe.wav")), resourceManager);
            Assert.That(wavMessage?.Format, Is.EqualTo(MsgSound.FormatType.Wav), "a raw .wav file");

            var textFile = new DreamValue(resourceManager.LoadResource("sound_output_probe.txt"));
            Assert.That(DreamConnection.CreateSoundMessage(textFile, resourceManager), Is.Null, "a file that is not a sound");
            Assert.That(DreamConnection.CreateSoundMessage(new DreamValue("sound_output_probe.ogg"), resourceManager), Is.Null, "text naming a sound file");
        });
    }
}
