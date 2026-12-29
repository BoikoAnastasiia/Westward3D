"""Offline reputation balance trial. A day spent escorting is never idle."""
from dataclasses import dataclass


@dataclass(frozen=True)
class Standing:
    score: int = 0
    idle: int = 0

    def home_day(self, rules, help_neighbours=False):
        score = self.score
        idle = self.idle + 1
        if score < 0:
            if help_neighbours:
                score = min(0, score + rules['local_help'])
            elif idle % rules['days_per_point_recovered'] == 0:
                score += 1
        elif score > 0:
            elapsed = idle - rules['grace_days']
            if elapsed > 0 and elapsed % rules['days_per_point_lost'] == 0:
                score -= 1
        return Standing(score, idle)

    def finish(self, rules, outcome, misconduct=None):
        # The trial summarises the choice and the final report in one call.
        change = rules['outcomes'][outcome]
        if outcome == 'fallback_success':
            change = min(change, max(0, -self.score))
        elif outcome == 'ordinary_success':
            change = min(change, max(0, rules['ordinary_ceiling'] - self.score))
        if misconduct is not None:
            change = rules['misconduct'][misconduct] + min(0, change)
        return Standing(max(rules['min'], min(rules['max'], self.score + change)))

    def offers(self, rules, letters, chapter=3):
        gates = rules['thresholds']
        if self.score < gates['ordinary']:
            return {'fallback'}
        offers = {'ordinary'}
        offers.update(c for c in ('courier', 'merchant') if self.score >= gates[c])
        if self.score >= gates['challenge'] and 'family' in letters:
            offers.add('express')
            if 'merchant' in offers:
                offers.add('valuables')
        if self.score >= gates['bank'] and {'express','valuables'} <= letters:
            offers.add('bank')
        return {o for o in offers if chapter >= rules['from_chapter'].get(o, 1)}
