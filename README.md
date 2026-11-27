# WICKFALL — projet complet (Unity 6000.6.7f1)

## État honnête (à lire d'abord)
- **Je n'ai pas pu ouvrir Unity** : rien n'a été compilé ni joué. J'ai seulement vérifié par programme : équilibre des accolades/parenthèses des 18 scripts C#,
  présence de tous les sprites/sons utilisés, niveau accessible du spawn au brasero final (Python).
- Les **scènes, prefabs, tiles et tilemaps sont générés automatiquement par un script d'éditeur** à la première ouverture (pas de clic).
  Je n'ai pas écrit les fichiers .unity/.prefab à la main, car sans Unity pour les valider c'est le moyen le plus sûr de livrer une scène corrompue.
- `Packages/` et la plupart de `ProjectSettings/` ne sont **pas** fournis : je ne connais pas les versions de paquets de Unity 6.6 et je ne veux pas en inventer.
  Seul `ProjectSettings/ProjectVersion.txt` (6000.6.7f1, donnée par vous) est présent ; Unity crée le reste à l'ouverture.

## Deux façons de l'utiliser
**A) (recommandé, le plus sûr) dans votre projet actuel, déjà fonctionnel en 6.6.7f1**
1. Fermez rien, copiez `Assets/WickfallGame` et `Assets/WickfallMainMenu` de ce dossier dans le dossier `Assets` de votre projet (acceptez de remplacer).
2. Revenez dans Unity et attendez la compilation : le jeu se construit tout seul (Console : « Wickfall: project ready »). MainMenu s'ouvre. **Play.**

**B) Ouvrir ce dossier directement**
1. Unity Hub → Add → Add project from disk → dossier `WICKFALL_COMPLETE` → ouvrir avec 6000.6.7f1.
2. Même construction automatique. Si Unity affiche des erreurs de paquets ou d'Input, utilisez la voie A (je ne peux pas tester ce chemin).

Si rien ne se construit : menu **Wickfall > Rebuild Everything (Menu + Game)**. Pour contrôler la scène : **Wickfall > Verify Game Scene (Part 2)**.
Les scènes sont créées dans `Assets/Scenes/` (MainMenu.unity, Game.unity), ajoutées au Build Settings (MainMenu = 0, Game = 1).
Une ancienne `Game.unity` est copiée dans `WickfallBackups/` (à côté de `Assets`) avant remplacement. Le MainMenu existant n'est jamais reconstruit.

## Contrôles
| Action | Touches |
|---|---|
| Déplacement | WASD ou flèches |
| Sprint (consomme de la cire) | Shift |
| Attaque (coûte un peu de cire) | Espace, J ou clic gauche |
| Pause / Reprendre | Échap (ou P) |

## Ce qui est réalisé (code écrit, non testé dans Unity)
- **Niveau** : 56×32 tuiles, 6 salles + couloirs de terre, murs en briques, obstacles (piliers, caisses, gravats), ombres, torches, vitraux, toiles. Tilemaps Floor/Walls/Obstacles avec colliders.
- **Joueur** : mouvement 4 directions, animation marche (face/dos), sprint, attaque, knockback, invulnérabilité courte.
- **Cire** : 100 max, brûle lentement, perdue au contact des ennemis, récupérée par éclats de cire et braziers ; 0 cire = mort.
- **Lumière** : la lumière du joueur rétrécit avec la cire (et vacille plus fort) ; torches et braziers éclairent. Obscurité sans URP ni shader (texture mise à jour par script).
- **Ennemis** : Ombres (9) et Gardien fondant (1) : errance, détection (rayon + ligne de vue), poursuite, attaque avec préparation, vie, mort, drop de cire.
- **Brasiers** : 1 checkpoint (sauvegarde + cire pleine + regain en restant près) et 1 brasier final = victoire.
- **UI** : barre de cire, compteurs (braziers, ennemis), aide des touches, flash de dégâts, Pause, Game Over (Réessayer au brasier / Recommencer / Menu), Victoire.
- **Flux** : MainMenu → Play (nouvelle partie) / Continue (reprend au dernier brasier) → Game → Pause/Resume/Restart/Game Over/Victoire → MainMenu.
- **Sons** : 8 effets synthétisés (coup, impact, blessure, ramassage, brasier, mort ennemie, victoire, game over).

## Seule modification de votre Main Menu
`MainMenuController.cs` : le bouton **Continue** appelait `Play()` ; il appelle maintenant `Continue()` (enregistre `wickfall.continue = 1` pour reprendre au brasier), `Play()` enregistre 0.
Design et scène du menu inchangés. L'original est dans `_Backup_Originaux/`.

## Limites connues
- Un seul niveau ; pas de musique ; sprites de personnages découpés d'une feuille JPG (qualité de bord moyenne) ; animations par échange de sprites (pas d'Animator).
- Attaque/ennemis réglés « au jugé » (équilibrage non testé en jeu).
- Si la Console montre une erreur de compilation, envoyez-la moi : un seul script en erreur bloque la construction automatique.
