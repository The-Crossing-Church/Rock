import { defineComponent, PropType } from "vue"
import { AttributeBag } from "../../../ViewModels/attributeBag"
import RockField from "@Obsidian/Controls/rockField.obs"
import DetailEdit from "./detailEdit"
import helper from "../../Helpers/helper"

export default defineComponent({
  name: "EventDashboard.Components.SSP.EditModal",
  components: {
    "tcc-edit-detail": DetailEdit,
    "rck-field": RockField,
  },
  props: {
    request: Object,
    existing: Array,
    locations: Array,
    createdBy: Object,
    modifiedBy: Object,
    sections: String,
    requestValidation: Object,
    editCategories: Array,
    viewCategories: Array,
    regAttrs: Array as PropType<AttributeBag[]>,
    discountAttrs: Array as PropType<AttributeBag[]>,
    inventoryAttrs: Array as PropType<AttributeBag[]>,
    locationSetUp: Array as PropType<any[]>,
    inventoryList: Array as PropType<any[]>,
  },
  setup() {

  },
  data() {
    return {
      helper: helper
    };
  },
  created() {
    
  },
  computed: {
    requestAttrs() {
      let sections = [] as any
      let editCategorySet = new Set(this.editCategories)
      let statusAttrs = this.helper.sectionInfo.map(s => s.status)
      if(this.request?.attributeValues) {
        Object.keys(this.request.attributeValues).forEach(key => {
          if(!statusAttrs.includes(key)) {
            let attrCategories = new Set(this.request?.attributes[key]?.categories.map(c => c.name))
            let intersection = attrCategories.intersection(editCategorySet)
            if(intersection.size > 0) {
              let section = sections.filter(s => s.cat == [...intersection][0])[0]
              if(!section) {
                sections.push({ cat: [...intersection][0], attrs: [] })
                section = sections[sections.length - 1]
              } 
              section.attrs.push({ key: key, attr: this.request?.attributes[key], value: this.request?.attributeValues[key] })
            }
          }
        })
      }
      return sections
    }
  },
  methods: {
    getSectionName(category: string) {
      let name = ""
      if(this.helper?.sectionInfo) {
        name = this.helper.sectionInfo.filter(si => si.cat == category)[0].section
      }
      return name ?? category
    },
    
  },
  watch: {
    
  },
  mounted() {
    
  },
  template: `
<div>
  <h4>Edit: {{request.title}}</h4>
  <tcc-edit-detail
    v-for="e in request.childItems" 
    :key="e.idKey"
    :detail="e"
    :request="request"
    :existing="existing"
    :editCategories="editCategories"
    :regAttrs="regAttrs"
    :discountAttrs="discountAttrs"
    :inventoryAttrs="inventoryAttrs"
    :locationSetUp="locationSetUp"
    :inventoryList="inventoryList"
    :locations="locations"
  ></tcc-edit-detail>

  <div v-for="(section, idx) in requestAttrs" :key="idx">
    <h4 class="text-accent">{{getSectionName(section.cat)}}</h4>
    <div class="row row-eq-height">
      <div v-for="(av, aIdx) in section.attrs" :key="aIdx" class="col col-xs-12 col-md-6">
        <rck-field
          :attribute="av.attr"
          v-model="request.attributeValues[av.attr.key]"
          :isEditMode="true"
        ></rck-field>
      </div>
    </div>
  </div>

</div>
`
});
