# Dofus Focus pour Mac

> Version d'essai : elle n'a pas encore été testée sur un vrai Mac.

Elle utilise [Hammerspoon](https://www.hammerspoon.org), une application gratuite.

## Installation

1. Télécharge Hammerspoon sur [sa page officielle](https://github.com/Hammerspoon/hammerspoon/releases/latest) (le fichier `.zip`), mets-le dans **Applications** et ouvre-le.
2. Quand le Mac le demande, autorise-le : **Réglages Système > Confidentialité et sécurité > Accessibilité > Hammerspoon**.
3. Ouvre l'application **Terminal**, colle cette ligne et appuie sur Entrée :

   ```bash
   mkdir -p ~/.hammerspoon && curl -fL https://github.com/evanordnoel07-maker/dofus-focus/raw/main/mac/dofus-focus.lua -o ~/.hammerspoon/dofus-focus.lua && { grep -qs 'dofus-focus' ~/.hammerspoon/init.lua || printf '\ndofusFocus = require("dofus-focus")\n' >> ~/.hammerspoon/init.lua; }
   ```

4. Clique sur l'icône de Hammerspoon (un marteau, en haut de l'écran) > **Reload Config**.

Le mot **Dofus** apparaît en haut de l'écran : clique dessus pour voir tes personnages.

## Raccourcis

| Raccourci | Action |
|---|---|
| Ctrl+1 à Ctrl+8 | Aller au personnage 1 à 8 |
| Ctrl+Espace | Personnage suivant |
| Ctrl+Maj+Espace | Personnage précédent |

Si le Mac utilise déjà Ctrl+Espace, Dofus Focus prend Ctrl+Tab à la place. Le menu **Dofus** affiche le raccourci réellement actif. **Changer l'ordre** permet de suivre l'ordre d'initiative.

## Si ça ne marche pas

- **Rien ne se passe** : vérifie l'autorisation Accessibilité, puis refais **Reload Config**.
- **« Aucun Dofus ouvert »** alors que le jeu est lancé, ou **« Connexion… »** à la place du pseudo : note le titre exact de la fenêtre du jeu et signale-le.

## Désinstaller

Supprime la ligne `dofusFocus = require("dofus-focus")` du fichier `~/.hammerspoon/init.lua`, puis le fichier `~/.hammerspoon/dofus-focus.lua`.
