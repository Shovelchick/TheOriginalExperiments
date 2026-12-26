❰ [Manual contents](README.md)

# Game reference

Numbers on this page come from the source in `src/SurviveThis/Gameplay/` at version 0.0.3. They are a first balance pass and may change.

## Contents

* [The player](#the-player)
* [Weapons](#weapons)
* [Charms](#charms)
* [Enemies](#enemies)
* [Waves, swarms and bosses](#waves-swarms-and-bosses)
* [Experience and level-ups](#experience-and-level-ups)

## The player

| Stat | Value |
|------|-------|
| Health | 120 |
| Movement speed | 185 pixels per second |
| Pickup range | 75 pixels |
| Invulnerability after a hit | 0.55 seconds |
| Weapon slots | 4 |
| Charm slots | 5 |
| Weapon level cap | 8 |
| Charm level cap | 5 |

The "area" values below grow with the Wide Lantern charm, and "cooldown" values shrink with Quickened Flame. All damage grows with Ember Heart.

## Weapons

At level-up you can take a new weapon (while you have fewer than four) or raise one you already own. `L` stands for the weapon's level.

| Weapon | What it does | Damage | Rate and reach | Per-level notes |
|--------|--------------|--------|----------------|-----------------|
| **Ember Bolt** | Fires embers at the nearest enemy within 650 pixels. | 12 + 3.5 × L | One volley every 0.85 s, 8% faster per level. | 1 ember at L1-L2, 2 at L3-L4, 3 at L5-L6, 4 at L7-L8. Pierces 1 enemy from L4, 3 at L8. |
| **Spirit Wisps** | Wisps orbit you, burn enemies on contact and destroy enemy shots. | 6 + 2.2 × L per hit (each enemy at most every 0.45 s) | Orbit radius 82 + 5 × L pixels. | 1 wisp at L1, 2 at L2-L3, 3 at L4-L5, 4 at L6-L7, 5 at L8. |
| **Thorn Sweep** | A lash in the direction you last moved, in a 110 degree arc. | 13 + 4.5 × L | Every 1.45 s, 7% faster per level. Reach 88 + 7 × L pixels. | From L4 it also lashes behind you. |
| **Frost Pulse** | A ring bursts outward, damaging and slowing every enemy it crosses. | 8 + 3.2 × L | Every 3.6 s, 7% faster per level. Radius 115 + 16 × L pixels. | Slows for 2 + 0.2 × L seconds, and more strongly at higher levels. |
| **Storm Thread** | Lightning arcs from the nearest enemy (within 480 pixels) to others (within 175 pixels of the last). | 12 + 4 × L, falling 7% on each jump | Every 2.1 s, 7% faster per level. | 2 + L jumps. An extra bolt at L4 and L8. |
| **Hearthfire** | A constant ring of fire around you. | 3 + 1.6 × L per tick | A tick every 0.4 s. Radius 66 + 9 × L pixels. | Larger and hotter each level. |

You always begin with one of Ember Bolt, Spirit Wisps or Thorn Sweep.

## Charms

Charms are passive. Each can be taken up to level 5 and the effect stacks per level.

| Charm | Effect per level |
|-------|------------------|
| **Ember Heart** | +12% damage. |
| **Quickened Flame** | Weapons recharge 7% faster. |
| **Swift Boots** | +8% movement speed. |
| **Hardy Heart** | +20 maximum health and heal 20. |
| **Lodestone** | +30% pickup range. |
| **Scholar's Lens** | +10% experience gained. |
| **Mending Moss** | Regenerate 0.6 health per second. |
| **Wide Lantern** | +10% weapon area and reach. |

If you have no useful upgrades left to offer, a level-up card called **Hearty Feast** restores 40% of your health instead.

## Enemies

Values are base figures at the start of the run. Health and contact damage grow over time (see below).

| Enemy | Health | Speed | Contact damage | Behaviour | Experience |
|-------|--------|-------|----------------|-----------|------------|
| **Gloomcrawler** | 10 | 56 | 5 | Walks straight at you. | 1 |
| **Dusk Moth** | 4 | 105 | 3 | Fast and fragile; arrives in groups of three. | 1 |
| **Rot Spitter** | 22 | 46 | 6 | Keeps its distance and spits slow shots every 3 to 4 seconds. At most 8 at a time. | 2 |
| **Hollow Wraith** | 38 | 88 | 9 | Fast, ghostly. | 3 |
| **Stone Brute** | 110 | 40 | 15 | Slow and heavy; barely knocked back. | 8 |
| **The Hollow King** (boss) | 650 | 50 | 18 | See [bosses](#waves-swarms-and-bosses). | 60 plus a treasure cache and a heart |

## Waves, swarms and bosses

| Mechanic | Detail |
|----------|--------|
| Spawn rate | Starts around 1.2 enemies per second and rises with time. |
| Enemy cap on screen | The smaller of 520 and 140 + 38 × minutes elapsed. |
| Health scaling | Enemy health is multiplied by 1 + 0.26 × m + 0.016 × m², where m is minutes elapsed. |
| Damage scaling | Enemy contact damage is multiplied by 1 + 0.06 × m. |
| When each type appears | Crawlers from the start; Moths from 1:00; Spitters from 2:00; Wraiths from 3:30; Brutes from 5:00. |
| Swarms | A ring of Dusk Moths closes in at 1:10 and about every 75 seconds after. |
| Bosses | The Hollow King arrives at 3:00, 6:00 and 9:00. |
| Boss health | 650 × (1 + 0.45 × m). |
| Boss attacks | A ring of 10 shots every 4 seconds, and 8 Gloomcrawlers summoned every 8 seconds. |
| Boss reward | A treasure cache (one free level-up) and a heart that restores half your health. |
| Dawn | At 10:00 every enemy is destroyed and the run is won. |

Stragglers that fall far behind are moved back to just outside the screen, so the pressure stays up.

## Experience and level-ups

The experience needed to reach the next level is `floor(4 + 3 × (L − 1) + 0.4 × (L − 1)²)`, where `L` is your current level. In the automated test runs, winning runs ended between levels 33 and 44.

Gem values are scaled up slightly over time. To avoid flooding the screen, once there are more than about 320 gems on the ground, new experience is merged into existing gems.

❰ [Manual contents](README.md)
