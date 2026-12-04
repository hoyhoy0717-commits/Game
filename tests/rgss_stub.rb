# RGSS1 (RPG Maker XP) 최소 스텁 — 리눅스에서 로직 테스트용. 게임에는 넣지 마세요.
class Color
  attr_accessor :red, :green, :blue, :alpha
  def initialize(r = 0, g = 0, b = 0, a = 255); @red, @green, @blue, @alpha = r, g, b, a; end
end
class Rect
  attr_accessor :x, :y, :width, :height
  def initialize(x, y, w, h); @x, @y, @width, @height = x, y, w, h; end
end
class Font
  class << self; attr_accessor :default_name, :default_size; end
  self.default_size = 22
  attr_accessor :name, :size, :color, :bold
  def initialize; @size = Font.default_size; @color = Color.new; end
end
class Bitmap
  attr_reader :width, :height
  attr_accessor :font
  def initialize(w, h); @width, @height = w, h; @font = Font.new; @disposed = false; end
  def rect; Rect.new(0, 0, @width, @height); end
  def fill_rect(*a); end
  def draw_text(*a); end
  def blt(*a); end
  def stretch_blt(*a); end
  def clear; end
  def text_size(s); Rect.new(0, 0, s.unpack("U*").size * 20, 22); end
  def dispose; @disposed = true; end
  def disposed?; @disposed; end
end
class Viewport; def initialize(*a); end; def dispose; end; end
class Sprite
  attr_accessor :bitmap, :x, :y, :z, :ox, :oy, :zoom_x, :zoom_y, :opacity, :visible, :mirror, :angle, :color
  def initialize(v = nil); @x = @y = @z = 0; @visible = true; @opacity = 255; end
  def update; end
  def dispose; end
end
class Window
  attr_accessor :x, :y, :z, :width, :height, :contents, :active, :visible, :index, :back_opacity, :windowskin, :cursor_rect, :opacity
  def initialize(x = 0, y = 0, w = 32, h = 32); @x, @y, @width, @height = x, y, w, h; @visible = true; @active = true; end
  def update; end
  def dispose; end
end
class Window_Base < Window
  def initialize(x, y, w, h); super(x, y, w, h); end
  def normal_color; Color.new(255, 255, 255); end
  def system_color; Color.new(192, 224, 255); end
  def disabled_color; Color.new(255, 255, 255, 128); end
  def knockout_color; Color.new(255, 64, 0); end
end
class Window_Selectable < Window_Base
  def initialize(x, y, w, h); super; @item_max = 1; @column_max = 1; @index = -1; end
end
class Window_Command < Window_Selectable
  def initialize(w, cmds); super(0, 0, w, cmds.size * 32 + 32); @item_max = cmds.size; @index = 0; end
end
module Graphics
  @frames = 0
  class << self; attr_accessor :frames; end
  def self.update; @frames += 1; raise "무한 루프 의심" if @frames > 2_000_000; end
  def self.transition(*a); end
  def self.freeze; end
end
module Input
  C = 13; B = 12; DOWN = 2; UP = 8; X = 14; Y = 15; Z = 16; A = 11; LEFT = 4; RIGHT = 6; CTRL = 22
  @script = []
  class << self; attr_accessor :script; end
  def self.update; @cur = @script.empty? ? Input::C : @script.shift; end
  def self.trigger?(k); k == @cur; end
  def self.repeat?(k); k == @cur; end
  def self.press?(k); false; end
end
module RPG
  class AudioFile; def initialize(*a); end; end
  module Cache; def self.battler(n, h); raise Errno::ENOENT, n; end; def self.battleback(n); Bitmap.new(640, 320); end; end
  class Item; attr_accessor :name; def initialize(n); @name = n; end; end
end
class Game_System
  attr_accessor :battle_bgm, :battle_end_me, :playing_bgm
  def se_play(*a); end; def me_play(*a); end; def bgm_play(*a); end; def bgm_stop; end
  def map_interpreter; @int ||= Interpreter.new; end
end
class Interpreter
  def running?; false; end
  def clear; end
  def execute_command; true; end
end
class Game_Character; def increase_steps; end; def terrain_tag; 1; end; end
class Game_Player < Game_Character; def moving?; false; end; def straighten; end; end
class Game_Party
  attr_reader :gold
  def initialize; @gold = 0; @items = Hash.new(0); end
  def gain_gold(n); @gold += n; end
  def lose_gold(n); @gold -= n; end
  def item_number(id); @items[id]; end
  def gain_item(id, n); @items[id] += n; end
  def lose_item(id, n); @items[id] -= n; end
end
class Game_Temp; attr_accessor :map_bgm, :message_window_showing, :player_transferring, :player_new_map_id, :player_new_x, :player_new_y, :player_new_direction; end
class Game_Map; attr_accessor :need_refresh, :map_id; def battleback_name; ""; end; end
class Scene_Map; def update; end; end
class Window_Selectable
  def update
    return unless @active and @item_max > 0 and @index >= 0
    @index = (@index + 1) % @item_max if Input.repeat?(Input::DOWN)
    @index = (@index - 1) % @item_max if Input.repeat?(Input::UP)
  end
end
class Scene_Gameover; end
Words = Struct.new(:gold)
SysData = Struct.new(:decision_se, :cancel_se, :buzzer_se, :cursor_se, :escape_se, :battle_start_se, :words)
