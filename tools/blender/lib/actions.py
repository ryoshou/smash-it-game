"""Helpers for Blender actions (animation takes)."""


def fcurves(action):
    """An action's F-curves: Blender 5 keeps them in layers → strips → channel bags."""
    if hasattr(action, "fcurves"):
        return list(action.fcurves)
    return [c for layer in action.layers for strip in layer.strips for bag in strip.channelbags for c in bag.fcurves]
