# Simulation boundary

The small first-slice simulation lives in src/Core/Simulation.cs to avoid an unnecessary assembly layer. Extract subsystem implementations here as inventory, combat and industry grow; retain Core for IDs, contracts and shared value objects. Neither library should depend on Godot scenes.
