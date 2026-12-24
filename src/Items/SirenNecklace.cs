namespace Siren
{
    internal sealed class SecondWind : StatusEffect
    {
        public override void Setup(Character character)
        {
            base.Setup(character);
            if (
                character is Player player
                && player.GetSEMan().HaveStatusEffect(SEMan.s_statusEffectWet)
            )
                player.AddStamina(35f);
        }

        public override bool IsDone() => true;
    }

    internal sealed class SirenNecklace : SE_Stats
    {
        public override void UpdateStatusEffect(float dt)
        {
            base.UpdateStatusEffect(dt);
            // Rain and immersion still reset Wet. Advance its timer without editing the shared effect.
            var wet = m_character.GetSEMan().GetStatusEffect(SEMan.s_statusEffectWet);
            if (wet && wet.m_ttl > 0)
                wet.SetDuration(wet.GetDuration() + dt);
        }
    }
}
