# Dofus Focus

Une petite barre Windows pour jouer plusieurs comptes Dofus et passer de l'un à l'autre.

**[Télécharger Dofus Focus 2.1](../../raw/main/DofusFocus-2.1.zip)** (Windows 10 ou 11, rien à installer)

**Sur Mac :** [version d'essai et installation](mac/README.md)

## Installation

1. Télécharge le zip, puis fais un clic droit > **Extraire tout**.
2. Double-clique sur `DofusFocus.exe`.
3. Si Windows affiche « Windows a protégé votre ordinateur », clique sur **Informations complémentaires**, puis **Exécuter quand même**. Le programme n'est pas signé par un éditeur ; son code source complet est dans [`source/DofusFocus.cs`](source/DofusFocus.cs).

## Utilisation

- Un bouton apparaît pour chaque personnage connecté. Celui affiché à l'écran est en doré.
- **Clic** : passer sur ce personnage.
- **Clic droit** : le déplacer, pour suivre l'ordre d'initiative.
- **Bouton ≡** : raccourcis, masquer la barre, barre verticale, toujours au premier plan, quitter.

| Raccourci par défaut | Action |
|---|---|
| Ctrl+1 à Ctrl+8 | Aller au personnage 1 à 8 |
| Ctrl+Espace | Personnage suivant |
| Ctrl+Maj+Espace | Personnage précédent |

Les raccourcis se changent dans **≡ > Raccourcis…**. S'ils ne répondent pas quand Dofus est au premier plan, lance Dofus Focus en administrateur.

## Ce qu'il fait, et ce qu'il ne fait pas

Dofus Focus met seulement au premier plan la fenêtre que tu choisis. Il n'envoie aucune touche ni aucun clic au jeu, ne recopie pas tes actions et ne se connecte pas à internet.

Les réglages sont dans `%APPDATA%\DofusFocus`. Supprime ce dossier pour tout remettre à zéro.

Projet personnel, non affilié à Ankama. Dofus est une marque d'Ankama.
