#!/usr/bin/env python3
"""
Script pour réduire le fichier log en supprimant les lignes
"Volume trop petit" répétitives consécutives.
"""

import sys

def filter_log(input_file, output_file):
    """Filtre les lignes Volume trop petit répétitives."""
    
    with open(input_file, 'r', encoding='utf-8') as f:
        lines = f.readlines()
    
    filtered_lines = []
    prev_was_volume_trop_petit = False
    
    for line in lines:
        is_volume_line = "Volume trop petit" in line
        
        if is_volume_line:
            # Garder seulement si la ligne précédente n'était pas déjà "Volume trop petit"
            if not prev_was_volume_trop_petit:
                filtered_lines.append(line)
            # else: ignorer cette ligne car elle est identique à la précédente
        else:
            filtered_lines.append(line)
        
        prev_was_volume_trop_petit = is_volume_line
    
    with open(output_file, 'w', encoding='utf-8') as f:
        f.writelines(filtered_lines)
    
    print(f"Original: {len(lines)} lignes")
    print(f"Filtré: {len(filtered_lines)} lignes")
    print(f"Lignes supprimées: {len(lines) - len(filtered_lines)}")
    print(f"Fichier sauvegardé: {output_file}")

if __name__ == "__main__":
    input_file = "Prompt/log.txt"
    output_file = "Prompt/log_filtered.txt"
    
    filter_log(input_file, output_file)
