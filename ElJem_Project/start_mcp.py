import bpy
import addon_utils

try:
    addon_utils.enable("blender_mcp", default_set=True)
    print("BLENDER_MCP_ADDON_ENABLED")
except Exception as e:
    print("ERROR_ENABLING_ADDON:", e)

try:
    bpy.ops.blendermcp.start_server()
    print("BLENDER_MCP_SERVER_STARTED_SUCCESS")
except Exception as e:
    print("ERROR_STARTING_SERVER:", e)
